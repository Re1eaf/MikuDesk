using System;
using System.Windows.Media;
namespace MikuDesk
{
    internal sealed partial class PlushPattern
    {
        void BerryPin(double x,double y,double z,double rot){
            Move(x,y);Turn(rot);Size(z);
            P("M-1 29 Q-16 22 -24 4 C-36 -24 -19 -30 0 -26 C20 -30 32 -18 23 4 Q13 25 -1 29Z",R,4.3);
            P("M-21 -25 L-12 -31 L-5 -27 L-1 -37 L6 -29 L16 -31 L21 -23 L9 -20 L1 -13 L-8 -21Z",Moss,3.6);
            Oval(-12,-9,2.5,4,Milk);Oval(10,-8,2.5,4,Milk);
            Oval(0,3,2.5,4,Milk);Oval(-8,11,1.9,2.8,Milk);Oval(8,11,1.9,2.8,Milk);
            Pop(3);
        }
        void Cake(){
            P("M-108 51 Q-105 -9 -56 -11 L63 -11 Q103 -3 108 51 Q-10 78 -108 51Z",B,4.6);
            Path("M-95 24 Q8 40 95 24",null,A,11);
            P("M-113 16 Q-110 -11 -79 -9 Q-74 -31 -43 -21 Q-16 -48 12 -29 Q40 -39 60 -17 Q104 -26 111 11 Q116 34 95 36 Q87 37 83 24 L81 41 Q71 60 58 45 L55 31 Q35 41 23 28 L21 41 Q11 57 -5 41 L-8 25 Q-28 37 -44 22 Q-55 52 -73 39 L-81 20 Q-99 41 -113 16Z",Milk,4.7);
            for(int j=-2;j<=2;j++){
                Move(j*44,56-j*j*1.7);
                Path("M-26 0 Q-24 -17 -3 -23 Q-1 -24 -2 -30 Q20 -29 25 0 Q4 19 -26 0Z",Milk,I,3.5);
                Path("M-11 -3 Q5 -7 6 -16",null,Pink,3.6);Pop();
            }
            BerryPin(-53,-16,.93,-20);BerryPin(63,-8,.81,26);
        }
        void Lemon(double x,double y,double size,double deg){
            Move(x,y);Turn(deg);Size(size/40);
            O(0,0,40,40,R,4);
            Dot(0,0,32,Milk);Dot(0,0,26,R);
            for(int i=0;i<8;i++){Turn(i*45);Line(0,0,0,-29,Milk,4);Pop();}
            Dot(0,0,6,Milk);Pop(3);
        }
        void TeaLeaf(double x,double y,double z,double rot){
            Move(x,y);Turn(rot);Size(z);
            P("M2 24 C-26 24 -33 1 -34 -22 Q0 -24 2 24Z",D,3.9);
            P("M-3 25 Q-7 -18 38 -31 Q43 16 -3 25Z",H,3.9);
            Path("M-19 -6 L0 24 L21 -7",null,K,3.6);
            Pop(3);
        }
        void Soda(){
            // One striped straw is tucked into the soda foam.
            Move(47,14);Turn(19);
            P("M-11 10 V-70 Q-11 -82 0 -82 H53 V-61 H11 V10Z",Milk,4.3);
            Path("M-9 -55 L9 -43 M-9 -27 L9 -15 M12 -79 L22 -64 M35 -79 L45 -64",null,CoralRed,8);
            Pop(2);
            P("M-101 40 C-130 9 -84 -22 -64 -14 Q-43 -42 -7 -22 Q29 -42 51 -16 Q89 -21 90 8 Q132 19 103 48 Q89 35 72 43 Q58 72 30 50 Q0 67 -18 47 Q-44 65 -59 43 Q-85 54 -101 40Z",Milk,4.7);
            Path("M-58 27 Q-43 37 -24 29 Q-10 47 10 32 Q30 41 46 27",null,Pool,6);
            Dot(-42,8,6,Pool);Dot(19,14,10,Pool);Dot(40,3,5,Pool);
            Move(-77,-2);Turn(-35);Size(.86);
            P("M0 16 Q-32 22 -29 -28 Q0 -25 0 16 M0 16 Q-1 -31 41 -20 Q39 9 0 16Z",G,4);
            Pop(3);
        }
        void Caramel(double x,double y,double z){
            Move(x,y);Size(z);
            O(0,16,55,14,Milk,4);
            P("M-46 12 L-33 -28 Q0 -47 33 -28 L46 12 Q29 30 0 27 Q-27 30 -46 12Z",G,4.3);
            P("M-36 -21 Q-33 -40 0 -40 Q34 -40 36 -21 Q36 -7 26 -8 V-1 Q19 8 14 -1 L13 -11 Q-3 -5 -16 -14 Q-32 -8 -36 -21Z",B,3.8);
            Pop(2);
        }
        void Pudding(){
            // A fluted custard beret. The caramel and cherry share its pivot.
            P("M-122 53 Q-113 -37 -4 -33 Q111 -37 121 50 Q94 87 53 66 Q16 86 -17 69 Q-66 88 -84 62 Q-105 73 -122 53Z",G,5.2);
            P("M-113 24 Q-82 -47 -5 -39 Q86 -43 108 19 Q114 41 94 44 Q78 46 72 24 Q42 30 35 14 Q12 28 -10 17 V37 Q-18 56 -33 38 L-34 17 Q-49 29 -67 20 Q-77 39 -96 39 Q-113 39 -113 24Z",B);
            Path("M-83 1 Q-62 -17 -41 -15 M-26 -18 H-19",null,H,7);
            P("M-33 -22 C-62 -40 -16 -52 -18 -70 Q-3 -66 6 -59 C38 -53 39 -45 34 -40 C60 -16 10 -14 -2 -24 Q-23 -15 -33 -22Z",Milk,4.2);
            Path("M-21 -34 Q5 -39 6 -55",null,H,4.7);
            Path("M-77 47 Q-78 60 -56 62 M20 50 Q19 59 9 62",null,Milk,6);
        }
        void Matcha(){
            P("M-125 27 C-105 -40 -8 -58 74 -18 Q135 11 122 57 Q-30 87 -125 27Z",D,5.1);
            P("M-124 22 C-121 -32 -39 -58 -10 -18 C35 31 -23 87 -93 60 Q-126 51 -124 22Z",H,4.8);
            Path("M0 39 Q64 59 108 33",null,Leaf,8);
            P("M16 22 Q6 -2 26 -6 Q18 -13 36 -25 Q38 -32 34 -40 C68 -42 73 -22 70 -18 Q104 6 83 23 Q47 33 16 22Z",Milk);
            Path("M29 9 Q46 1 47 -14",null,H,5);
            Dot(19,-10,13,R,I,4);Dot(66,-25,14,R,I,4);Dot(86,1,14,R,I,4);
            Oval(13,-14,4,2.8,Pink);Oval(61,-30,4,2.8,Pink);Oval(81,-4,4,2.8,Pink);
        }
    }
}
