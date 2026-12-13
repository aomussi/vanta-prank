"""Offline annotation for short local video files. No desktop or device input."""
import json
import sys
import os
from pathlib import Path
import math
import subprocess as sp
from contextlib import contextmanager
import traceback
import numpy as np
import cv2 as cv

cv.setNumThreads(2)
ROOT = Path.cwd()
FPS = 30
ALLOWED = ('.mp4', '.mkv', '.mov', '.m4v', '.webm', '.avi')
FLAGS = getattr(sp, "CREATE_NO_WINDOW", 0)


def say(*parts):
    print('|'.join(str(x) for x in parts), flush=True)


def stop_requested():
    if (ROOT / 'cancel').exists():
        raise InterruptedError()


def read_png(name):
    return cv.imdecode(np.fromfile(str(ROOT / name), np.uint8), cv.IMREAD_UNCHANGED)


def info(job):
    src = Path(job["file"])
    if not src.is_file() or src.suffix.lower() not in ALLOWED:
        raise ValueError("ローカルの動画ファイルを指定してください。")
    result = sp.run([job['probe'], '-v','error','-protocol_whitelist','file,pipe',
                     '-show_entries','stream=width,height,codec_type:stream_side_data=rotation:format=duration',
                     '-of','json',str(src)], capture_output=True, timeout=25, creationflags=FLAGS)
    if result.returncode:
        raise ValueError("録画を開けませんでした。MP4 ファイルをお試しください。")
    meta = json.loads(result.stdout)
    streams = meta.get('streams', [])
    video = next((s for s in streams if s['codec_type']=='video'), None)
    length = float(meta.get('format', {}).get('duration',0))
    if video is None or not math.isfinite(length) or length < .3:
        raise ValueError("長さを確認できる録画を選んでください。")
    w,h = video['width'],video['height']
    if any(abs(s.get("rotation",0))%180==90 for s in video.get('side_data_list', [])):
        w,h = h,w
    k = min(1,1920/w,1080/h)
    w,h = int(w*k)//2*2,int(h*k)//2*2
    if min(w,h)<140:
        raise ValueError("解像度が小さすぎます。")
    return w,h,length


@contextmanager
def source(job,w,h,start,frames):
    args=[job['encoder'],'-nostdin','-loglevel','error','-protocol_whitelist','file,pipe',
          '-ss','%.6f'%start,'-threads','3','-i',job['file'],'-an','-sn','-dn',
          '-map','0:v:0','-vf',f'fps={FPS},scale={w}:{h}:flags=bicubic,setsar=1',
          '-frames:v',str(frames),'-pix_fmt','bgr24','-threads','2','-f','rawvideo','pipe:1']
    proc=sp.Popen(args,stdout=sp.PIPE,stdin=sp.DEVNULL,creationflags=FLAGS)
    def get():
        for _ in range(frames):
            stop_requested()
            buf=proc.stdout.read(3*w*h)
            if len(buf)!=3*w*h:
                return
            yield np.frombuffer(buf,dtype=np.uint8).reshape(h,w,3)
    try:
        yield get()
    finally:
        proc.stdout.close()
        if proc.poll() is None:
            proc.terminate()
        proc.wait(timeout=8)


@contextmanager
def destination(job,w,h,start,duration):
    output = str(ROOT/'render.mp4')
    args=[job['encoder'],'-nostdin','-v','error','-y','-f','rawvideo','-pixel_format','bgr24',
          '-video_size',f'{w}x{h}','-framerate',str(FPS),'-i','pipe:0',
          '-ss','%.6f'%start,'-protocol_whitelist','file,pipe','-i',job['file'],
          '-map','0:v:0','-map','1:a:0?','-map_metadata','-1','-map_chapters','-1',
          '-t','%.6f'%duration,'-c:v','libx264','-threads','4','-preset','veryfast','-crf','16',
          '-pix_fmt','yuv420p','-vf','scale=out_color_matrix=bt709','-colorspace','bt709',
          '-color_trc','bt709','-color_primaries','bt709','-c:a','aac','-b:a','192k',
          '-movflags','+faststart',output]
    # The full-screen player composites the menu and annotations on this separate
    # copy. Both files use the same time base and video dimensions.
    args += ['-map','1:v:0','-map','1:a:0?','-map_metadata','-1','-map_chapters','-1',
             '-t','%.6f'%duration,'-vf',f'fps={FPS},scale={w}:{h}:flags=bicubic,setsar=1',
             '-c:v','libx264','-threads','3','-preset','veryfast','-crf','16',
             '-pix_fmt','yuv420p','-c:a','aac','-b:a','192k',str(ROOT/'playback.mp4')]
    proc=sp.Popen(args,stdin=sp.PIPE,stdout=sp.DEVNULL,creationflags=FLAGS)
    try:
        yield proc.stdin
        proc.stdin.close()
        if proc.wait(timeout=60)!=0:
            raise ValueError('動画の書き出しが失敗しました。')
    finally:
        if proc.poll() is None:
            proc.terminate()
            proc.wait(timeout=8)


def appearance(frame):
    # Contrast and chroma preserve the shape of a brightly coloured moving prop.
    ycc=cv.cvtColor(frame,cv.COLOR_BGR2YCrCb)
    gray=ycc[:,:,0].copy()
    return gray,cv.merge((gray,ycc[:,:,1],ycc[:,:,2]))


def patch(im,rect):
    x,y,w,h=rect
    return cv.getRectSubPix(im,(max(3,int(round(w))),max(4,int(round(h)))),(float(x),float(y)))


def core(img):
    h,w=img.shape[:2]
    return img[round(h*.08):round(h*.58),round(w*.24):round(w*.76)]


def quality(a,b):
    if a.shape!=b.shape:
        b=cv.resize(b,(a.shape[1],a.shape[0]))
    if cv.meanStdDev(b)[1][0,0]<3 or cv.meanStdDev(a)[1][0,0]<3:
        return 0.0
    full=float(cv.matchTemplate(a,b,cv.TM_CCOEFF_NORMED)[0,0])
    inside=float(cv.matchTemplate(core(a),core(b),cv.TM_CCOEFF_NORMED)[0,0])
    return max(full,.82*inside+.18*full)


class ClipAnnotation:
    """Motion of one rectangle selected on the first decoded frame."""
    def __init__(self,gray,features,selection):
        fw,fh=gray.shape[1],gray.shape[0]
        x,y,w,h=map(float,selection)
        self.box=np.array([(x+w*.5)*fw,(y+h*.5)*fh,w*fw,h*fh],np.float32)
        if min(self.box[2:])<7:
            raise ValueError("枠が小さすぎます。BOT の全身を少し広めに囲んでください。")
        self.base=self.box.copy()
        self.ref=patch(features,self.box)
        self.model=self.ref.copy()
        self.missed=0
        self.velocity=np.zeros(2,np.float32)
        self.points=self.corners(gray)
        self.path=[self.box.copy()]

    def corners(self,gray):
        x,y,w,h=self.box
        x0,y0=max(0,int(x-.40*w)),max(0,int(y-.46*h))
        x1,y1=min(gray.shape[1],int(x+.40*w+1)),min(gray.shape[0],int(y+.46*h+1))
        if x1-x0<6 or y1-y0<6:
            return None
        pts=cv.goodFeaturesToTrack(gray[y0:y1,x0:x1],42,.018,max(2,int(w/13)),blockSize=3)
        if pts is not None:
            pts+=np.array([x0,y0],np.float32)
        return pts

    def follow(self,before,gray):
        if self.points is None or len(self.points)<4 or self.missed:
            return None
        cfg=dict(winSize=(17,17),maxLevel=3,criteria=(cv.TERM_CRITERIA_EPS|cv.TERM_CRITERIA_COUNT,15,.025))
        new,status,error=cv.calcOpticalFlowPyrLK(before,gray,self.points,None,**cfg)
        old,ok,_=cv.calcOpticalFlowPyrLK(gray,before,new,None,**cfg)
        keep=(status[:,0]>0)&(ok[:,0]>0)&(error[:,0]<34)&(np.linalg.norm((old-self.points)[:,0,:],axis=1)<1.9)
        if np.count_nonzero(keep)<4:
            return None
        p=self.points[keep,0,:]
        q=new[keep,0,:]
        transform,inliers=cv.estimateAffinePartial2D(p,q,method=cv.RANSAC,ransacReprojThreshold=2.4,maxIters=60,confidence=.97)
        if transform is None or int(inliers.sum())<max(4,len(p)*.48):
            return None
        scale=math.hypot(transform[0,0],transform[0,1])
        if not .82<scale<1.2 or abs(transform[1,0])>.25:
            return None
        predicted=self.box.copy()
        predicted[:2]=transform[:,:2]@self.box[:2]+transform[:,2]
        predicted[2:]=self.base[2:]*np.clip(self.box[3]*(1+.79*(scale-1))/self.base[3],.44,2.25)
        if np.linalg.norm(predicted[:2]-self.box[:2])>max(90,self.box[3]*1.2):
            return None
        return predicted

    def recover(self,features,guess):
        # Search only near the last good position. Give up promptly on a cut.
        x,y,w,h=guess
        radius=int(min(138,max(26,h*(.47+min(3,self.missed)*.08))))
        l=max(0,int(x-w*.6-radius));r=min(features.shape[1],int(x+w*.6+radius))
        u=max(0,int(y-h*.6-radius));b=min(features.shape[0],int(y+h*.6+radius))
        roi=features[u:b,l:r]
        best=-1.;found=None
        for scale in (1.0,.93,1.07):
            tw,th=int(round(w*scale)),int(round(h*scale))
            if min(tw,th)<5 or r-l<=tw or b-u<=th:
                continue
            tpl=cv.resize(self.model,(tw,th))
            if cv.meanStdDev(tpl)[1][0,0]<3:
                continue
            score=cv.matchTemplate(roi,core(tpl),cv.TM_CCOEFF_NORMED)
            _,peak,_,(px,py)=cv.minMaxLoc(score)
            if peak>best:
                best=peak
                found=np.array([l+px+tw*.5-round(tw*.24),u+py+th*.5-round(th*.08),tw,th],np.float32)
        if found is None or best<(.66 if self.missed else .56):
            return None
        if quality(self.ref,patch(features,found))<.28:
            return None
        return found

    def refine(self,features,box):
        # Correct accumulated subpixel drift against the first frame.
        x,y,w,h=box
        tpl=core(self.ref)
        ph,pw=tpl.shape[:2]
        ref_h,ref_w=self.ref.shape[:2]
        mx,my=round(ref_w*.24),round(ref_h*.08)
        crop=patch(features,box)
        zoomed=cv.resize(crop,(ref_w,ref_h))
        radius=min(5,mx,my,ref_w-pw-mx)
        if radius<1:return box
        roi=zoomed[my-radius:my+ph+radius,mx-radius:mx+pw+radius]
        scores=cv.matchTemplate(roi,tpl,cv.TM_CCOEFF_NORMED)
        _,peak,_,(dx,dy)=cv.minMaxLoc(scores)
        if peak>.47 and peak-scores[radius,radius]>.035:
            box[0]+=.54*(dx-radius)*w/ref_w
            box[1]+=.54*(dy-radius)*h/ref_h
        return box

    def step(self,before,gray,features,frame_number):
        if self.missed>8:
            self.path.append(None)
            return
        candidate=self.follow(before,gray)
        if candidate is not None:
            candidate=self.refine(features,candidate)
            view=patch(features,candidate)
            if quality(self.model,view)<.49 or quality(self.ref,view)<.245:
                candidate=None
        if candidate is None:
            guess=self.box.copy()
            guess[:2]+=self.velocity*min(3,self.missed+1)
            candidate=self.recover(features,guess)
        if candidate is not None:
            x,y,w,h=candidate
            if x-w*.22<0 or x+w*.22>gray.shape[1] or y-h*.22<0 or y+h*.22>gray.shape[0]:
                candidate=None
        if candidate is None:
            self.missed+=1
            self.path.append(None)
            return
        self.velocity=.4*self.velocity+.6*(candidate[:2]-self.box[:2])/(self.missed+1)
        self.missed=0
        self.box=candidate.copy()
        self.points=self.corners(gray)
        if frame_number%3==0:
            fresh=cv.resize(patch(features,self.box),(self.ref.shape[1],self.ref.shape[0]))
            if quality(self.ref,fresh)>.45:
                self.model=cv.addWeighted(self.model,.85,fresh,.15,0)
        self.path.append(self.box.copy())

    def finish(self):
        # Use adjacent stored frames to remove a one-frame wobble, without lag.
        out=[]
        for i,row in enumerate(self.path):
            if row is None:
                out.append(None)
                continue
            if 0<i<len(self.path)-1 and self.path[i-1] is not None and self.path[i+1] is not None:
                row=.2*self.path[i-1]+.6*row+.2*self.path[i+1]
            out.append(row.tolist())
        return out

def annotate(img,row,n,ratio,style):
    x,y,w,h=row
    a,b,c,d=round(x-w*.5),round(y-h*.5),round(x+w*.5),round(y+h*.5)
    thick=max(1,round(ratio*2))
    shadow=(24,16,15)
    edge=[(80,63,255),(239,242,63),(97,241,176)][style]
    arm=max(4,round(min(w*.33,h*.19)))
    cv.rectangle(img,(a,b),(c,d),shadow,thick,cv.LINE_AA)
    cv.rectangle(img,(a,b),(c,d),edge,1,cv.LINE_AA)
    for side,dx in ((a,1),(c,-1)):
        for top,dy in ((b,1),(d,-1)):
            points=np.array([(side+arm*dx,top),(side,top),(side,top+arm*dy)],np.int32)
            cv.polylines(img,[points],False,shadow,thick+2,cv.LINE_AA)
            cv.polylines(img,[points],False,edge,thick,cv.LINE_AA)
    off=max(4,round(7*ratio))
    cv.line(img,(a-off,b),(a-off,d),shadow,thick+2)
    cv.line(img,(a-off,b+1),(a-off,d-1),(126,244,66),thick)
    for i in (1,2,3):
        v=b+round(h*i/4)
        cv.line(img,(a-off-1,v),(a-off+1,v),shadow,1)
    font=cv.FONT_HERSHEY_SIMPLEX
    f=max(.34,ratio*.45)
    name='DUMMY  0'+str(n+1)
    (tw,th),_=cv.getTextSize(name,font,f,1)
    ly=b-max(9,round(10*ratio))
    if ly<th+6:
        ly=d+th+9
    lx=round(x-tw*.5)
    cv.rectangle(img,(lx-6,ly-th-4),(lx+tw+6,ly+4),shadow,-1)
    cv.putText(img,name,(lx,ly),font,f,(248,247,249),1,cv.LINE_AA)


def blend(frame,badge,x,y):
    h,w=badge.shape[:2]
    if x<0 or y<0 or x+w>frame.shape[1] or y+h>frame.shape[0]:
        return
    roi=frame[y:y+h,x:x+w]
    mask=badge[:,:,3:4].astype(np.float32)/255
    roi[:]=(roi*(1-mask)+badge[:,:,:3]*mask).astype(np.uint8)


def draw_job(job,w,h,start,length):
    raw=job['regions']
    if not 1<=len(raw)<=3:
        raise ValueError("録画上の BOT を囲んでください。")
    frames=max(1,int(length*FPS+.001))
    tracks=[]
    k=min(1,1280/w,800/h)
    aw,ah=round(w*k),round(h*k)
    count=0
    corrections={}
    for row in job.get("corrections",[]):
        frame,index=int(row[0]),int(row[1])
        if 0<frame<frames and 0<=index<len(raw):
            corrections[(frame,index)]=row[2:]
    with source(job,w,h,start,frames) as images:
        previous=None
        for i,frame in enumerate(images):
            small=frame if k==1 else cv.resize(frame,(aw,ah),interpolation=cv.INTER_AREA)
            gray,feat=appearance(small)
            if previous is None:
                tracks=[ClipAnnotation(gray,feat,r) for r in raw]
            else:
                for index,tr in enumerate(tracks):
                    selection=corrections.get((i,index))
                    if selection is None:
                        tr.step(previous,gray,feat,i)
                    else:
                        fresh=ClipAnnotation(gray,feat,selection)
                        fresh.path=tr.path+fresh.path
                        tracks[index]=fresh
            previous=gray
            count+=1
            if i%4==0:say("track",count,frames)
    if count<4:raise ValueError('再生できる区間が短すぎます。')
    paths=[t.finish() for t in tracks]
    for (fr,idx),rect in corrections.items():
        if fr<count:
            x,y,rw,rh=rect
            paths[idx][fr]=[(x+rw*.5)*aw,(y+rh*.5)*ah,rw*aw,rh*ah]
    positions=[]
    for path in paths:
        track=[]
        for row in path:
            if row is None:track.append(None)
            else:
                x,y,rw,rh=row
                track.append([(x-rw*.5)/aw,(y-rh*.5)/ah,rw/aw,rh/ah])
        positions.append(track)
    (ROOT/'positions.json').write_text(json.dumps(positions),encoding='utf-8')
    mul=np.array([w/aw,h/ah,w/aw,h/ah])
    coverage=[sum(row is not None for row in path) for path in paths]
    say("coverage",count,*coverage)
    ratio=min(w/1750.,h/1080.)
    mark=read_png("brand.png")
    menu=read_png("menu.png") if job["menu"] else None
    style=job['style']
    if style not in [0,1,2]:style=0
    rendered=0
    with source(job,w,h,start,count) as images, destination(job,w,h,start,count/FPS) as out:
        for i,frame in enumerate(images):
            annotated=frame.copy()
            if job['circle']:
                p=(round(w*.5),round(h*.5))
                r=max(2,round(ratio*job['angle']*2))
                cv.circle(annotated,p,r,(42,43,45),max(2,round(ratio*3)),cv.LINE_AA)
                cv.circle(annotated,p,r,(253,253,253),max(1,round(ratio*1.55)),cv.LINE_AA)
            for index,path in enumerate(paths):
                if path[i] is not None:
                    annotate(annotated,np.array(path[i])*mul,index,ratio,style)
            if job['strip']:blend(annotated,mark,int(16*ratio),int(14*ratio))
            if menu is not None and .8<=i/FPS<min(3.1,count/FPS-.15):
                blend(annotated,menu,int(56*ratio),(h-menu.shape[0])//2)
            if i==0:
                cv.imencode('.jpg',annotated,[cv.IMWRITE_JPEG_QUALITY,94])[1].tofile(str(ROOT/'poster.jpg'))
            out.write(memoryview(annotated))
            rendered+=1
            if i%4==0:say("render",rendered,count)
    if rendered<count:raise ValueError("映像の一部を出力できませんでした。")
    say('ready',rendered)


def main():
    job=json.loads((ROOT/'job.json').read_text(encoding='utf-8-sig'))
    w,h,duration=info(job)
    start=min(max(job.get("start",0),0),max(duration-(.038 if job.get('fix') else .3),0))
    length=min(job.get("length",10),duration-start,30)
    say("meta",w,h,round(duration*1000))
    if job['action']=='still':
        with source(job,w,h,start,1) as images:
            still=next(images,None)
            if still is None:raise ValueError("開始位置の映像を読み込めませんでした。")
            cv.imencode('.png',still)[1].tofile(str(ROOT/'still.png'))
        say("still")
    elif job['action']=='build':
        draw_job(job,w,h,start,length)


if __name__=='__main__':
    try:main()
    except InterruptedError:
        say("cancelled")
        sys.exit(2)
    except Exception as err:
        traceback.print_exc()
        say('error',str(err).splitlines()[0][:180])
        sys.exit(1)

