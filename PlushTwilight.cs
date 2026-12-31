using System;
using System.Windows.Media;
namespace MikuDesk
{
    internal sealed partial class PlushPattern
    {
        void Lullaby(){
            P("M-134 79 C-123 -13 -80 -40 -12 -48 Q98 -71 158 40 Q166 60 146 61 L73 32 L90 75 Q-16 38 -134 79Z",A,5);
            Path("M114 15 Q78 -4 45 9 Q85 13 96 51 L141 54Z",B);
            Path("M85 37 Q73 11 51 10",null,I,4.3);
            Star(-38,-8,16,Milk,-12);Star(43,-27,10,R,33);Star(-83,11,8,R,-10);
            Dot(11,7,5,Milk);Dot(-69,-15,4.5,Milk);
            P("M-147 84 Q-144 47 -108 34 C-34 2 42 7 110 43 Q125 50 113 78 C32 45 -55 50 -123 97 Q-143 103 -147 84Z",G,4.7);
            Path("M-121 71 Q-100 51 -59 45 M-47 41 L-39 39",null,H,6);
        }
        void Glacier(){
            P("M-120 61 L-120 -9 L-70 24 L-59 -41 L-30 6 L0 -75 L29 6 L59 -41 L70 24 L119 -10 L111 57 Q-4 26 -120 61Z",B,4.9);
            Path("M-110 6 L-86 25 L-108 37Z M-52 -19 L-35 21 L-57 21Z M0 -65 V18 L-21 13Z M50 -16 L46 21 L60 25Z M107 5 L88 26 L106 41Z",Milk);
            Path("M-115 45 Q5 0 108 44",null,Milk,7.3);
            P("M0 -14 L28 24 L0 64 L-28 24Z",R,4.3);
            Path("M0 -7 V25 L-19 24Z M21 25 L0 53 V25Z",A);
            Dot(-83,36,7.4,G,I,2.9);Dot(83,36,7.4,G,I,2.9);
            Spark(15,-49,10,Milk);Dot(-67,-45,6,Milk);
        }
        void Pumpkin(double x,double y,double z){
            Move(x,y);Turn(20);Size(z);
            P("M-6 -20 Q-17 -43 8 -40 L10 -23Z",Moss,4);
            O(-14,0,23,28,R);O(14,0,23,28,R);
            Path("M-14 -28 Q0 -34 14 -28 M-14 28 Q0 34 14 28",Honey,I,4);
            Path("M-30 -4 L-17 -15 L-9 -1Z M10 -1 L18 -15 L28 -4Z M-21 7 L-10 11 L-6 6 L2 12 L11 7 L21 8 Q1 33 -21 7Z",K);
            Pop(3);
        }
        void Witch(){
            P("M-129 26 Q-104 -33 -73 -67 Q-44 -105 -1 -85 Q52 -75 79 -52 L43 -35 L84 26Z",B,5.2);
            Path("M-100 -11 Q-61 -40 -35 -37 L5 -46 L-8 -60 L35 -41 Q63 -6 64 23Z",A);
            Path("M-2 -74 L43 -35",null,I,4);
            P("M-106 -13 Q-2 -26 60 -8 L79 31 L-123 46Z",R,4);
            Box(-48,-18,41,34,7,G,I,4.5);Box(-38,-9,21,16,2,K);
            P("M-186 53 Q-171 24 -65 14 C39 2 161 24 165 66 Q168 90 118 85 Q28 47 -107 74 Q-191 96 -186 53Z",A,5.4);
            Path("M-142 52 Q-74 24 59 39",null,H,6);
            Moon(-44,-51,18,G,7,3.5);
            Star(66,-49,16,G,-13,3.3);
        }
        void Pulse(){
            // A stitched digital 39, legible without a display font.
            P("M-136 85 Q-130 13 -67 -11 Q0 -42 78 -8 Q132 13 137 88 L114 81 Q100 34 43 25 Q-55 5 -112 82Z",A,5.3);
            Path("M-123 56 Q-100 24 -76 21 M124 66 Q109 40 86 26",null,R,7);
            Box(-62,-14,124,71,16,K,I,5);
            Box(-54,-6,108,55,11,null,H,3.1);
            Path("M-35 5 H-9 V37 H-35 M-30 21 H-9",null,Milk,7.2);
            Path("M31 21 H8 V5 H32 V37 H20",null,G,7.2);
            Dot(-45,18,2.4,R);Dot(44,18,2.4,R);
        }
    }
}
