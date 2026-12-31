using System;
using System.Windows.Media;
namespace MikuDesk
{
    internal sealed partial class PlushPattern
    {
        void Ears(bool left){
            if(!left){Scale(-1,1);}
            switch(id){
                case 1:
                    if(left){
                        P("M-97 66 C-142 40 -166 -62 -123 -79 C-82 -96 -68 -12 -52 26Z",Milk,5.2);
                        Path("M-100 39 C-120 7 -144 -43 -119 -57 C-103 -64 -91 -32 -73 25Z",H);
                    }else{
                        P("M-38 43 C-62 -72 -142 -85 -165 -3 C-175 41 -129 69 -111 28 Q-105 15 -103 -2 L-94 55Z",Milk,5.2);
                        Path("M-62 35 Q-67 -6 -105 -27 Q-120 -36 -142 -12 Q-126 -40 -110 -41 Q-78 -45 -52 20Z",H);
                        Path("M-136 5 Q-144 19 -125 30 Q-120 21 -115 -5 Q-123 -14 -136 5Z",Pink);
                        Path("M-102 -2 Q-106 -23 -133 -17",null,I,4);
                    }
                    break;
                case 2:
                    P("M-130 76 Q-150 20 -135 -42 Q-131 -58 -114 -50 Q-55 -22 -34 27Z",K,5.5);
                    Path("M-119 53 L-127 30 Q-128 -17 -118 -28 Q-88 -11 -74 14Z",Pink);
                    Path("M-130 51 L-116 27 L-106 44 L-98 17 L-82 46Z",K);
                    break;
                case 3:
                    O(-97,16,56,53,A,5.4);
                    O(-97,16,34,33,B,3.6);Oval(-106,5,13,7,R);break;
                case 4:
                    O(-103,27,60,57,K,5.7);
                    Path("M-142 21 Q-134 -9 -111 -12",null,ColorBrush("#50646A"),9);break;
                case 5:
                    P("M-130 82 L-156 45 L-142 51 C-161 7 -154 -51 -139 -78 Q-132 -87 -122 -74 Q-94 -27 -42 4 L-43 61Z",H,5.1);
                    Path("M-128 -57 Q-149 -18 -129 34 L-83 21Z",R);
                    Path("M-131 45 Q-148 3 -120 4 L-111 14 L-104 -3 L-80 28Z",Milk);
                    Path("M-147 -29 Q-139 -31 -113 -50 L-121 -63 L-130 -77 L-135 -74 Q-147 -49 -147 -29Z",p.Shade);
                    break;
                case 6:
                    P("M-125 78 C-164 24 -137 -56 -84 -47 Q-44 -44 -42 25Z",R,5.3);
                    O(-95,-7,28,31,Milk,4.1);
                    break;
                case 7:
                    P("M-90 59 Q-132 42 -167 62 Q-203 86 -187 104 Q-154 122 -107 95Z",A,5);
                    Path("M-169 86 Q-155 77 -136 79",null,H,5);
                    break;
                case 8:
                    P("M-67 47 Q-95 10 -130 21 Q-140 41 -127 79 Q-160 100 -150 125 Q-109 123 -76 85Z",B);
                    Path("M-117 42 L-90 66 L-125 101",null,Milk,6);
                    break;
                case 11:
                    O(-117,69,43,43,D,4.8);O(-117,69,30,30,Milk,3.8);
                    Path("M-115 67 C-100 63 -102 84 -120 82 C-146 77 -134 43 -110 45",null,D,6);break;
                case 13:
                    P("M-61 50 L-121 -28 L-125 11 L-161 -1 L-139 48 L-157 53 L-123 90Z",A,4.7);
                    Path("M-139 23 L-116 32 L-116 15 L-96 58Z",D);
                    break;
                case 14:
                    P("M-85 28 Q-123 17 -180 41 Q-150 58 -167 81 Q-145 74 -140 100 Q-126 91 -113 121 L-84 67Z",B);
                    Path("M-108 69 Q-121 54 -144 51",null,H,5.7);
                    break;
                case 15:
                    P("M-124 64 L-139 -43 L-112 -52 L-40 20 L-54 68Z",A,5.8);
                    P("M-106 28 L-120 -26 L-63 29Z",left?R:G,4);
                    Path("M-128 -38 L-115 -42 L-88 -14",null,Milk,4.6);
                    break;
            }
            if(!left)Pop();
        }

        void Frog(){
            const string hood="M-144 115 C-153 12 -83 -27 0 -26 C77 -26 143 17 138 109 Q116 96 93 79 Q0 102 -96 78 Q-119 103 -144 115Z";
            P(hood,R,5.1);
            Path("M-137 94 Q-128 16 -31 -8 Q-67 -1 -103 42Z",Leaf);
            Dot(-70,38,11,Pink);Dot(70,38,11,Pink);
            Path("M-27 23 Q-17 39 0 31 Q18 39 27 23",null,I,4.8);
            P("M-152 101 C-138 60 -60 56 -1 60 C61 56 137 62 148 99 Q149 114 126 109 C42 88 -25 88 -128 110 Q-149 118 -152 101Z",A);
            Path("M-119 87 Q-74 70 -24 74",null,Milk,5);
            Line(-10,73,2,73,Milk,5);
        }
        void Whale(){
            const string crown="M-143 91 C-134 28 -105 -24 -4 -25 Q106 -26 134 75 L135 121 Q43 72 -68 92 L-144 125Z";
            P(crown,A,5.2);
            Path("M-113 82 Q-62 41 0 48 Q73 45 121 88 Q77 70 0 79 Q-51 69 -113 82Z",Milk);
            Path("M-168 121 Q-117 74 -15 76 Q84 70 146 115 Q139 139 99 124 Q58 101 -4 105 Q-96 106 -134 134 Q-160 139 -168 121Z",Milk,I,4.7);
            for(int i=0;i<2;i++){
                int x=(i==0?-1:1);
                Dot(x*68,37,9,I);Dot(x*68-2,34,2.8,Milk);
                Oval(x*80,54,12,5,Pink);
            }
            Path("M-20 37 Q0 54 20 37",null,I,4);
            Path("M-93 107 L-91 120 M-52 95 L-51 105 M-4 91 V103 M51 94 L52 107 M92 103 L94 117",null,Mist,4);
        }

        void Bee(double x,double y,double z){
            Move(x,y);Turn(23);Size(z);
            P("M-7 -8 C-32 -35 -12 -43 1 -17 Q9 -43 23 -29 Q34 -17 7 -8Z",Milk,3.6);
            O(0,1,26,18,Sun,4);
            Path("M-11 -14 Q-6 0 -11 16 M3 -16 Q8 1 3 16",null,K,6.7);
            Dot(16,-1,3.5,I);Pop(3);
        }
        void Bamboo(){
            Move(100,82);Turn(18);
            P("M-12 4 Q-45 -5 -49 -42 Q-11 -39 -12 4Z",Leaf,4);
            P("M-12 3 Q-12 -35 25 -50 Q33 -20 -12 3Z",B,4);
            P("M-10 7 Q15 -17 45 0 Q31 18 -10 7Z",D,4);
            Dot(-13,5,11,R,I,3.6);Dot(1,15,10,R,I,3.6);
            Pop(2);
        }
        void WaterDrop(double x,double y,double z){
            Move(x,y);Size(z);
            P("M0 -23 Q17 -4 17 6 Q17 23 0 23 Q-17 23 -17 6 Q-17 -4 0 -23Z",Pool,4.2);
            Oval(-6,7,3,6,Milk);Pop(2);
        }
        void Hat(){
            switch(id){
                case 6: Frog();break;
                case 7: Whale();break;
                case 8: Cake();break;
                case 9: Soda();break;
                case 10: Pudding();break;
                case 11: Matcha();break;
                case 12: Lullaby();break;
                case 13: Glacier();break;
                case 14: Witch();break;
                case 15: Pulse();break;
                case 3:
                    Path("M-29 12 Q-8 -18 4 7 Q17 -18 33 15",null,I,4.3);break;
                case 4:
                    P("M-105 36 Q-93 -12 0 -13 Q93 -12 111 42 Q29 20 -5 46 Q-35 25 -105 36Z",A);
                    break;
            }
        }

        void Clip(bool left){
            switch(id){
                case 1:
                    if(left){
                        Bow(-109,62,.91,R,Milk,-23);Flower(-103,59,24,Milk,Sun,5);
                        Flower(-69,38,13,R,Milk,23,2.6);
                    }else{
                        Flower(98,80,17,Milk,R,39);
                        Flower(75,59,11,Milk,Sun,-7,2.5);
                    }
                    break;
                case 2:
                    if(left){
                        Line(-120,86,-82,70,K,12);Line(-120,86,-82,70,Sun,5);
                        Line(-116,104,-83,92,K,11);Line(-116,104,-83,92,Milk,4.6);
                    }else {Bow(98,69,.96,R,Milk,21);Bell(103,96,15);}
                    break;
                case 3:
                    if(left)Bee(-102,68,1);
                    else{Line(79,68,105,83,K,10);Line(79,68,105,83,Milk,4.5);}
                    break;
                case 4:
                    if(left){Line(-120,99,-83,80,K,11);Line(-116,110,-96,101,B,6);}
                    else Bamboo();
                    break;
                case 5:
                    if(!left)Scale(-1,1);
                    Path("M-125 46 Q-84 68 -71 31 M-108 52 Q-143 70 -125 106",null,I,10);
                    Path("M-125 46 Q-84 68 -71 31 M-108 52 Q-143 70 -125 106",null,R,5.1);
                    Flower(-104,50,22,R,Sun,4);Bell(-124,110,13.6);
                    if(!left)Pop();
                    break;
                case 6: if(!left)WaterDrop(117,110,.9);break;
                case 7: if(left)Star(-115,100,26,G,-22,3.9);break;
                case 8:
                    if(left)BerryPin(-104,82,.87,-21);
                    else Flower(99,81,24,Milk,Sun,8);
                    break;
                case 9:
                    if(left)Lemon(-102,60,41,-11);
                    break;
                case 10:
                    if(left)Bow(-109,77,.76,R,G,-31);
                    else {P("M79 97 L109 83 L112 92 L82 108Z",Milk,3);Heart(103,69,12,R,12,3);}
                    break;
                case 11:if(!left)TeaLeaf(100,78,.94,18);break;
                case 12:
                    if(left)Moon(-90,88,22,R,-24);
                    else Star(93,91,16,G,16,3);
                    break;
                case 13:
                    if(left)Flake(-106,74,29,R,5.2);
                    else Flake(98,72,26,R,5.2);
                    break;
                case 14:if(!left)Pumpkin(98,69,.84);break;
                case 15:
                    if(left) {
                        Path("M-124 80 L-111 55 H-97 L-112 80Z M-107 80 L-93 55 H-79 L-94 80Z",G,I,3.1);
                    }else{
                        Move(105,85);Turn(21);Box(-13,-16,26,32,7,K,I,3.1);Line(-7,0,7,0,R,5.5);Line(0,-7,0,7,R,5.5);Pop(2);
                    }
                    break;
            }
        }
    }
}
