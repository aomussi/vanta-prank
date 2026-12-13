using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Vanta {
    // Ink.A fictional practice arena for the setup preview only.
    internal static partial class Scenery {
        static void Sky(Ink d){
            d.Grad(0,0,1920,620,Ink.C(0x4796ba),Ink.C(0xffe7c5));
            d.Disc(1148,152,83,Ink.A(Ink.C(0xfff5d6),213));
            for(int i=40;i>0;i--) d.Disc(1148,152,80+i*7,Ink.A(Ink.C(0xffedbd),4));
            Random rand=new Random(735);
            for(int i=0;i<44;i++){
                float x=rand.Next(-200,1870), y=rand.Next(38,330);
                float w=rand.Next(84,375),h=rand.Next(3,26);
                d.Poly(Ink.A(Ink.C(0xfff6eb),rand.Next(22,99)),x,y,x+w*.42f,y-h,x+w*.67f,y-h*1.4f,x+w*.77f,y-h*.65f,x+w,y-h*.55f,x+w*.44f,y+3);
            }
            for(int i=0;i<3;i++){
                float x=750+i*33,y=190-i*16+i*i*4;
                d.Path(Ink.A(Ink.C(0x435366),170),1.6f,x,y-4,x+7,y,x+14,y-6);
            }
            d.Poly(Ink.C(0x9dabb5),0,430,173,162,299,264,400,196,605,379,771,277,888,320,998,222,1069,293,1111,265,1284,380,1433,201,1552,310,1629,268,1722,344,1920,189,1920,603,0,603);
            d.Poly(Ink.C(0xf5e1cf),888,320,998,222,976,265,945,294,953,281);
            d.Poly(Ink.C(0xdad5cc),986,284,998,222,1069,293,1009,260,1006,281,993,263);
            d.Poly(Ink.C(0xf6e3dc),1325,328,1433,201,1400,284,1406,255);
            d.Poly(Ink.C(0x87939f),1433,201,1552,310,1528,357,1439,242,1438,266);
            for(int i=0;i<38;i++){
                float x=i*51;float y=rand.Next(330,452);
                float w=rand.Next(36,145);
                d.Poly(Ink.C(0xac9291),x-53,546,x,y+49,x+w*.5f,y,x+w*.85f,y+68,x+w,540);
                d.Poly(Ink.C(0xd8b097),x-6,y+103,x,y+49,x+w*.5f,y,x+w*.33f,y+90,x+w*.26f,y+68);
            }
            d.Grad(0,227,1920,338,Ink.A(Ink.C(0xffdfb2),0),Ink.A(Ink.C(0xffdfb2),168));
        }
        static void Rock(Ink d,float x,float y,float w,float h,int seed,bool far) {
            GraphicsState st=d.G.Save();
            d.G.TranslateTransform(x,y); d.G.ScaleTransform(w/200,h/400);
            Color light=Ink.C(far?0xe0ae85:0xe49764),mid=Ink.C(far?0xc88e76:0xb76346),
                side=Ink.C(far?0x996f71:0x683c39),deep=Ink.C(far?0x8f6a6a:0x472d31);
            d.Poly(mid,-32,400,2,244,5,175,22,157,25,58,52,5,122,0,168,64,172,224,199,244,208,308,253,400);
            d.Poly(light,5,175,22,157,25,58,52,5,122,0,62,22,42,61,48,110,34,100,33,172,16,206,-3,252);
            d.Poly(side,122,0,168,64,172,224,199,244,208,308,253,400,110,400,113,293,95,252,131,191,116,125,127,68,106,66);
            d.Poly(deep,154,171,166,105,172,224,199,244,208,308,253,400,216,400,170,288,166,230,151,218);
            d.Poly(light,-32,399,25,250,72,200,87,203,59,246,46,318,37,301,35,370);
            d.Poly(side,46,318,58,240,89,196,80,233,85,255,66,242);
            Random rand=new Random(seed);
            for(int i=0;i<64;i++){
                int u=rand.Next(30,152),v=rand.Next(60,350);
                int q=rand.Next(2,27);
                d.Poly(Ink.A(rand.Next(2)==0?deep:light,rand.Next(15,65)),u,v,u+q,v-4,u+q-4,v+rand.Next(2,20),u-3,v+rand.Next(3,40));
            }
            d.G.Restore(st);
        }
        static void Canyon(Ink d){
            Rock(d,392,131,210,430,6,true);Rock(d,490,256,255,289,5,true);
            Rock(d,713,352,130,184,1,true);Rock(d,1163,347,114,184,3,true);
            Rock(d,1377,243,156,302,8,true);Rock(d,1483,292,106,281,6,true);
            Rock(d,266,193,164,372,5,false);Rock(d,1512,160,312,434,7,false);
            Rock(d,1696,77,353,538,1,false);
            Rock(d,1594,320,240,283,13,false);
            Rock(d,-157,-93,343,776,9,false);Rock(d,76,136,218,458,1,false);
            Rock(d,-16,301,192,330,2,false);
            d.Grad(0,316,1920,250,Ink.A(Ink.C(0xffd9ad),0),Ink.A(Ink.C(0xffd9ad),108));
        }
        static void Flag(Ink d,float x,float y,float scale){
            GraphicsState st=d.G.Save();
            d.G.TranslateTransform(x,y);d.G.ScaleTransform(scale,scale);
            Color steel=Ink.C(0x283240);
            d.Box(-7,-12,14,333,steel); d.Box(-6,-12,3,333,Ink.C(0x778289));
            d.Box(-14,-9,119,10,steel);d.Box(-14,-10,119,2,Ink.C(0xabb2a6));
            d.Path(steel,4,0,-36,0,-9,89,-9);
            d.Box(12,3,82,205,Ink.C(0xc23720));
            d.Poly(Ink.C(0xd64b20),12,5,65,3,40,208,12,208);
            d.Poly(Ink.C(0xaa2c1b),92,3,95,207,52,207,85,106);
            d.Poly(Ink.C(0xd64b20),12,208,94,208,53,250);
            d.Mark(25,60,56,Ink.C(0xffedcd));
            for(int i=0;i<4;i++)d.Box(27,167+i*5,52,2,Ink.A(Ink.White,175));
            d.Box(-11,-17,22,7,steel); d.Box(-7,-23,14,6,Ink.C(0xff9e65));
            d.G.Restore(st);
        }
        static void Wire(Ink d,float x1,float y1,float x2,float y2,float depth,float weight){
            using(Pen p=new Pen(Ink.A(Ink.C(0x253444),212),weight)){
                d.G.DrawBezier(p,x1,y1,x1+(x2-x1)*.33f,y1+depth,x1+(x2-x1)*.70f,y2+depth,x2,y2);
            }
        }
    }
}
