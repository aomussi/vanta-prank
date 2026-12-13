using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Vanta {
    // The simulated player list uses elapsed time only. It never looks at the
    // game or desktop. A private instance drives each independent preview.
    internal sealed class Population {
        readonly Random random;
        readonly bool[] present=new bool[3];
        int mode=-2,limit,number,changing=-1,removed=-1;
        double last=-1,next,transition;
        public Population() : this(Guid.NewGuid().GetHashCode()) {}
        internal Population(int seed){random=new Random(seed);}
        double Delay(){
            if(number==0)return 1.45+random.NextDouble()*1.65;
            if(number==3)return 1.8+random.NextDouble()*2.05;
            return 2.7+random.NextDouble()*3.45;
        }
        int ChooseSlot(bool add){
            // Keep the nearest player in view more often; rotate other markers.
            if(add&&!present[0]&&random.Next(100)<65)return 0;
            int pick=-1,seen=0;
            for(int k=0;k<3;k++){
                if(present[k]==add)continue;
                if(add&&removed==k&&number<2)continue;
                if(!add&&k==0&&number>1&&random.Next(100)<68)continue;
                if(random.Next(++seen)==0)pick=k;
            }
            if(pick<0)for(int k=0;k<3;k++)if(present[k]!=add)return k;
            return pick;
        }
        void Change(){
            bool plus=number==0||(number<limit&&random.Next(100)<(number==1?78:39));
            changing=ChooseSlot(plus);
            present[changing]=plus;
            number+=plus?1:-1;
            if(!plus)removed=changing;
            transition=next;
            next+=Delay();
        }
        public void Update(DisplaySettings v,double t){
            int choice=v.Choice;
            if(choice!=mode||t<last||last<0||t-last>90){
                mode=choice;limit=v.Limit;
                number=choice<0?1:choice;
                for(int i=0;i<3;i++)present[i]=i<number;
                changing=removed=-1;next=t+2.2+random.NextDouble()*1.1;
            }
            if(mode<0&&limit!=v.Limit){
                limit=v.Limit;
                while(number>limit){int k=ChooseSlot(false);present[k]=false;number--;}
                changing=-1;next=t+Delay();
            }
            if(mode<0)while(t>=next)Change();
            last=t;
        }
        public byte Opacity(int index){
            if(index==changing){
                double p=Math.Max(0,Math.Min(1,(last-transition)/.34));
                p=p*p*(3-2*p);
                return (byte)Math.Round(255*(present[index]?p:1-p));
            }
            return present[index]?(byte)255:(byte)0;
        }
        public static void PaintMarker(Ink d,Actor actor,DisplaySettings v,byte opacity){
            if(opacity==0)return;
            if(opacity==255){Hud.Marker(d,actor,v);return;}
            // The native windows support an alpha value. For the embedded
            // preview, composite the same in-between frames onto the scene.
            using(Bitmap marker=Ink.Canvas(164,262))
            using(Graphics g=Graphics.FromImage(marker))
            using(ImageAttributes attrs=new ImageAttributes()){
                Ink pen=new Ink(g);g.TranslateTransform(82,231);Hud.Marker(pen,actor,v);g.Flush();
                ColorMatrix matrix=new ColorMatrix();matrix.Matrix33=opacity/255f;
                attrs.SetColorMatrix(matrix);
                d.G.DrawImage(marker,new Rectangle(-82,-231,164,262),0,0,164,262,GraphicsUnit.Pixel,attrs);
            }
        }
    }
}
