using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Vanta {
    internal static partial class Scenery {
        static void Station(Ink d,float x,float y,float s,string number,bool mirrored){
            GraphicsState st=d.G.Save(); d.G.TranslateTransform(x,y);d.G.ScaleTransform(mirrored?-s:s,s);
            Color baseColor=Ink.C(0x383f47), bright=Ink.C(0xe0d6c3),shade=Ink.C(0x77838b),edge=Ink.C(0x252e38),orange=Ink.C(0xd57326);
            d.Box(-127,-174,240,180,baseColor);
            d.Box(-70,-255,9,101,edge);d.Box(-67,-333,3,122,edge);
            d.Box(-54,-214,6,61,edge);d.Box(-52,-307,2,100,edge);
            d.Box(-86,-259,39,8,edge);d.Box(-113,-195,157,28,baseColor);
            d.Box(-99,-191,110,19,shade);d.Box(-85,-195,3,26,baseColor);
            d.Box(79,-237,11,156,edge); d.Box(76,-251,16,16,edge);
            d.Box(81,-247,8,9,Ink.C(0xff9553));
            for(int i=0;i<6;i++)d.Box(-116+i*44,-222,3,50,edge);
            d.Box(-116,-220,223,4,baseColor);d.Box(-116,-210,223,2,baseColor);
            d.Poly(shade,113,-177,189,-145,189,0,113,0);
            d.Poly(edge,88,-164,188,-133,188,-48,92,-51);
            d.Poly(bright,-141,-178,128,-178,138,-151,138,-137,-149,-137);
            d.Poly(shade,128,-178,201,-147,205,-123,138,-137);
            d.Box(-141,-177,270,4,Ink.C(0xfaf0d6));
            d.Box(-139,-151,275,6,orange);d.Box(-141,-137,263,10,edge);
            d.Box(-119,-122,221,49,Ink.C(0x253d48));
            for(int i=0;i<5;i++){
                d.Poly(Ink.C(0x58717b),-116+45*i,-119,-78+45*i,-119,-82+45*i,-103,-115+45*i,-84);
                d.Box(-118+45*i,-121,4,51,edge);
            }
            d.Box(-138,-72,273,14,shade);d.Box(-138,-72,273,4,bright);
            d.Poly(edge,115,-58,197,-48,197,4,115,4);
            d.Box(-129,-58,261,63,edge);d.Box(-68,-55,141,61,baseColor);
            d.Box(-60,-51,126,60,Ink.C(0x292d34));
            for(int i=0;i<6;i++)d.Box(-54,-48+i*8,113,3,Ink.C(0x51565a));
            d.Box(-47,-56,105,4,Ink.C(0xfada91));
            d.Box(-125,-58,41,63,bright);d.Box(87,-58,41,63,orange);
            d.Box(-125,-118,41,58,orange);d.Box(87,-118,41,61,bright);
            d.G.TranslateTransform(-105,-90); if(mirrored)d.G.ScaleTransform(-1,1);
            d.Text(number,0,0,28,Ink.White,Ink.Wide,1,true);
            d.G.Restore(st);
        }
        static void Crate(Ink d,float x,float y,float s,bool rust,bool reverse){
            GraphicsState st=d.G.Save(); d.G.TranslateTransform(x,y);d.G.ScaleTransform(reverse?-s:s,s);
            Color trim=Ink.C(0x303740),hi=Ink.C(0xb4aea2), face=rust?Ink.C(0xa5532a):Ink.C(0x616e73),side=rust?Ink.C(0x65362b):Ink.C(0x333f4a);
            d.Poly(Ink.A(Ink.C(0x211d24),113),-85,-14,184,-9,257,12,24,14);
            d.Poly(trim,-84,-105,72,-105,141,-90,141,-10,72,0,-84,0);
            d.Poly(hi,-80,-105,-41,-112,133,-100,72,-93);
            d.Box(-81,-99,150,95,face);
            d.Poly(side,73,-100,138,-89,138,-12,73,-5);
            for(int i=0;i<4;i++){
                d.Box(-69+33*i,-90,23,69,side); d.Box(-67+33*i,-86,20,68,face);
                d.Box(-53+33*i,-86,3,66,Ink.A(hi,131));
                d.Box(75+i*16,-88+2*i,6,71-3*i,trim);
            }
            d.Box(-84,-99,157,7,trim);d.Box(-83,-10,157,8,trim);
            for(int i=0;i<2;i++) {
                int p=-80+i*138;d.Box(p,-98,10,93,trim);
                d.Box(p,-81,10,11,Ink.C(0xffb138)); d.Box(p,-37,10,11,Ink.C(0xffb138));
            }
            d.Box(-58,-88,36,15,hi);d.Box(-56,-85,29,5,trim);
            d.Mark(-19,-69,35,Ink.A(Ink.C(0xfff0cc),172));
            d.G.Restore(st);
        }
        static void Floor(Ink d) {
            d.Grad(0,490,1920,590,Ink.C(0xefbb7c),Ink.C(0x895138));
            Random rng=new Random(71);
            for(int i=0;i<500;i++) {
                int x=rng.Next(1920),y=rng.Next(530,1080),r=rng.Next(1,24);
                d.Poly(Ink.A(i%2==0?Ink.C(0x642d20):Ink.C(0xffefb9),rng.Next(14,95)),x,y,x+r*2,y-r/4,x+r*3,y+r/6);
            }
            Color joint=Ink.C(0x35383d),rim=Ink.C(0xaca495);
            d.Poly(joint,0,1080,0,967,817,503,1090,503,1920,936,1920,1080);
            d.Poly(Ink.C(0x686863),0,1080,0,979,823,504,1085,504,1920,962,1920,1080);
            int[] segments={504,522,546,581,633,720,863,1100};
            for(int i=0;i<segments.Length-1;i++){
                float a=segments[i],b=segments[i+1],q=a-420,r=b-420;
                for(int j=-3;j<3;j++){
                    float u=j*.53f,v=u+.53f;
                    float s=r/180;
                    Color c=new Color[]{Ink.C(0x7e807d),Ink.C(0x747a79),Ink.C(0x757777),Ink.C(0x797975)}[rng.Next(4)];
                    d.Poly(c,960+u*q,a,960+v*q,a,960+v*r,b,960+u*r,b);
                    d.Line(960+u*q,a,960+u*r,b,joint,1+s);
                    d.Line(960+u*q+2,a,960+u*r+2*s,b,rim,.7f*s);
                    d.Line(960+u*q,a,960+v*q,a,joint,1+s);
                    d.Line(960+u*q,a+1+s,960+v*q,a+1+s,rim,s*.6f);
                    for(int k=0;k<12;k++){
                        float y=a+(b-a)*(float)rng.NextDouble(),pos=960+(y-420)*(u+.38f*(float)rng.NextDouble());
                        d.Line(pos,y,pos+.13f*(y-420),y,Ink.A(Ink.C(0x383b3e),rng.Next(7,31)),s*rng.Next(1,4));
                    }
                    d.Disc(960+(u+.045f)*r,b-s*4,1.5f*s,joint);
                    d.Disc(960+(v-.045f)*r,b-s*4,1.5f*s,joint);
                }
            }
            for(int dir=-1;dir<=1;dir+=2) {
                float x=960;
                for(int i=0;i<3;i++){
                    float a=dir*new float[]{1.59f,1.39f,.96f}[i];
                    float b=a+dir*new float[]{.08f,.045f,.025f}[i];
                    d.Poly(i==1?Ink.C(0xe5a435):i==2?Ink.C(0xbdb39f):joint,x+84*a,504,x+84*b,504,x+660*b,1080,x+660*a,1080);
                }
                for(int i=0;i<16;i++){
                    float y=560+1.35f*i*i, a=y-420;
                    d.Poly(joint,960+dir*a*1.04f,y,960+dir*a*1.18f,y,960+dir*a*1.21f,y+.019f*a,960+dir*a*1.06f,y+.019f*a);
                }
            }
            d.Grad(0,500,1920,326,Ink.A(Ink.C(0xffdaa1),88),Ink.A(Ink.C(0xffdaa1),0));
            d.Poly(Ink.A(Ink.C(0x232639),92),1920,729,1920,1080,751,1080,1221,931,1480,915);
            d.Poly(Ink.A(Ink.C(0x131e2f),86),0,692,807,882,764,914,1046,1080,0,1080);
        }
        public static Bitmap Make(int width,int height) {
            Bitmap image=Ink.Canvas(width,height);
            using(Graphics g=Graphics.FromImage(image)){
                Ink d=new Ink(g);
                g.ScaleTransform(width/1920f,height/1080f);
                Sky(d);Canyon(d);Floor(d);
                Wire(d,-22,5,795,345,147,3);Wire(d,120,4,795,350,166,2);
                Wire(d,800,344,1318,317,83,2);Wire(d,1318,316,1970,-39,116,5);
                Wire(d,1324,317,1964,0,131,2);
                Station(d,1253,536,.78f,"03",true);Station(d,780,531,.86f,"02",false);
                Station(d,1772,605,1.4f,"04",true);Station(d,206,646,1.78f,"01",false);
                Flag(d,467,150,1.35f); Flag(d,1453,216,1.1f);
                for(int i=0;i<5;i++)Crate(d,425+i*77,557,.49f,i%2==0,false);
                Crate(d,524,509,.55f,false,false);Crate(d,925,542,.33f,true,false);
                Crate(d,1500,584,.52f,false,true);
                Crate(d,227,736,1.34f,false,false);Crate(d,37,833,1.47f,true,false);
                Crate(d,1805,715,1.05f,true,true);Crate(d,1930,806,1.48f,false,true);
                Crate(d,1865,633,.84f,false,true);
                d.Grad(0,745,1920,335,Ink.A(Ink.C(0x071628),0),Ink.A(Ink.C(0x071628),121));
                d.Grad(0,0,461,1080,Ink.A(Ink.C(0x122031),99),Ink.A(Ink.C(0x122031),0),0);
                d.Grad(1459,0,461,1080,Ink.A(Ink.C(0x122031),0),Ink.A(Ink.C(0x122031),96),0);
            }
            return image;
        }
    }
}
