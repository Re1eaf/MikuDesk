using System;
using System.Windows.Media;
namespace MikuDesk
{
    internal sealed partial class PlushPattern
    {
        const string LeftTress="M454 747 C428 725 397 791 377 851 L352 920 C339 960 322 1014 329 1063 Q330 1083 362 1079 C432 1075 439 1042 443 1003 C447 946 449 899 457 832 C460 797 464 760 454 747 Z";
        const string RightTress="M697 756 C724 743 749 835 777 920 C789 955 814 1024 810 1057 Q809 1083 776 1079 C713 1078 684 1066 679 1023 C673 990 681 949 680 909 C681 846 676 762 697 756Z";
        void HairLength(bool left){
            string silhouette=left?LeftTress:RightTress;
            Path(silhouette,H);
            ClipTo(silhouette);
            // No ink, decoration or colour break across the folding seam.
            // The two tips remain separate registered cels even in a hug.
            if(!left){Move(1137,0);Scale(-1,1);}
            bool milk=id==1||id==5||id==8||id==10||id==13;
            Brush end=milk?Milk:D;
            Path("M465 749 L469 844 Q432 867 402 878 Q433 864 443 774Z",p.Shade);
            Path("M345 964 Q335 996 336 1024 Q337 1055 354 1061 Q355 1007 371 955 Q354 951 345 964Z",p.Shade);
            Path("M369 848 Q351 912 357 901 Q370 872 387 834Z",L);
            if(id==2||id==5||id==3||id==4){
                end=id==2||id==4?K:id==3?A:Milk;
                Path("M312 1003 Q334 1018 358 1015 L367 1006 L376 1018 Q405 1017 454 987 L465 1095 H310Z",end);
                Path("M345 986 Q391 1009 448 971",null,id==2||id==4?D:milk?D:A,8);
            }else if(id==6||id==7||id==9){
                Path("M310 991 Q335 977 359 996 T408 991 T466 982 V1110 H310Z",D);
                Path("M308 1031 Q341 1009 366 1030 T420 1021 T467 1024 V1110 H308Z",id==9?Milk:id==6?L:A);
                Dot(404,981,8,Milk);Dot(391,967,4,Milk);
            }else if(id==15){
                Path("M312 986 H343 V1004 H369 V1021 H394 V992 H422 V975 H466 V1115 H310Z",D);
                Path("M310 1022 H354 V1041 H380 V1060 H399 V1030 H418 V1015 H460 V1113 H310Z",K);
                Box(383,970,13,13,0,left?R:G);Box(400,1000,12,12,0,G);
            }else{
                Path("M311 1006 Q360 1026 414 982 Q433 970 456 968 V1113 H310Z",p.Shade);
                Path("M297 1040 Q382 1068 419 1000 Q444 968 465 981 V1114 H292Z",end);
                if(id==1||id==8||id==10||id==11){
                    Path("M313 1018 Q346 1033 364 1011 Q382 1023 398 999 Q420 1004 426 977 Q451 984 457 969",null,end,10);
                }
            }
            if(!left)Pop(2);
            double x=left?376:764,y=1044;
            bool animal=id==2||id==3||id==4;
            if(animal)Paw(x,y,16,left?-15:15,id==3?B:L);
            else if(id==5)Path(left?"M330 1050 Q369 1065 440 1028":"M692 1033 Q744 1065 810 1043",null,R,10);
            else if(id==1)Flower(x+5,y-50,14,Milk,Sun,18,0);
            else if(id==6||id==9){Dot(x,y-2,9,null,Milk,3.6);Dot(x+14,y-27,5,Milk);}
            else if(id==7||id==12)Star(x,y-1,15,left?Milk:G,left?-11:13);
            else if(id==8)Heart(x,y+1,11,R);
            else if(id==10||id==11){Dot(x-12,y+2,5,Milk);Dot(x+5,y-4,5,Milk);Dot(x+21,y-13,5,Milk);}
            else if(id==13)Flake(x,y-8,18,B,3.5);
            else if(id==14){Spark(x,y-8,15,G);Dot(x+20,y-18,4,R);}
            else if(id==15){
                for(int j=0;j<3;j++)Box(x-13+11*j,y-2-(j==1?3:0),6,j==1?23:14,2,j==0?R:G);
            }
            if(id!=15){
                Line(left?360:778,964,left?354:785,986,L,6.5);
                Dot(left?352:787,997,3.1,L);
            }
            Pop();Path(silhouette,null,I,4.8);
        }

        void Headset(){
            P("M431 818 Q442 792 477 806 L656 808 Q692 802 700 822 C711 864 694 899 674 904 H448 Q421 889 431 818Z",K);
            for(int i=0;i<2;i++){
                Move(565,693);
                if(i==1)Scale(-1,1);
                if(id==15){
                    Turn(12,-130,90);
                    Box(-170,23,53,113,17,K,I,5);
                    Box(-163,30,22,97,10,B,I,4);
                    Line(-153,51,-153,89,R,10);
                    Box(-156,102,9,8,1,G);
                    Pop();
                }else{
                    Brush pad=id==1||id==8?Milk:id==5?R:id==2?K:B;
                    P("M-154 114 Q-157 76 -140 34 Q-127 21 -98 31 L-92 111 Q-116 126 -154 114Z",pad);
                    Path("M-143 111 Q-144 70 -131 39",null,id==2||id==5?G:R,8.4);
                }
                Pop(i==1?2:1);
            }
        }

        void Fringe(){
            // The four silhouettes share the source face opening. Leave both
            // embroidered eyes readable even when the gaze and bangs disagree.
            const string hairBase="M-10 2 C-82 1 -122 51 -157 128 Q-144 132 -125 125 Q-125 204 -88 246 Q-85 220 -92 179 ";
            const string hairEnd=" Q101 222 86 249 Q118 225 119 147 C145 31 74 -1 -10 2Z";
            string peaks;
            switch(id){
                case 1:case 3:case 8:case 10:
                    peaks="Q-67 159 -57 111 Q-38 154 -12 158 Q-14 146 -11 138 Q8 165 32 167 Q46 147 42 106 Q62 150 91 175";
                    break;
                case 6:case 7:case 11:case 12:
                    peaks="Q-79 160 -66 114 Q-46 156 -42 151 L-36 130 Q-19 159 9 172 Q30 148 35 102 Q54 145 91 174";
                    break;
                case 4:case 5:case 14:case 15:
                    peaks="Q-73 156 -55 103 Q-54 136 -20 160 L-22 143 Q-3 171 20 178 Q37 148 38 103 Q53 131 91 171";
                    break;
                default:
                    peaks="Q-75 153 -55 101 Q-37 161 18 184 Q38 156 36 98 Q52 136 91 174";
                    break;
            }
            string fore=hairBase+peaks+hairEnd;
            // Side tufts, worked into the front lock by the same hinge as the fringe.
            Path(fore,H);
            ClipTo(fore);
            Path("M-138 123 Q-132 194 -87 219 L-73 279 H-155Z",D);
            Path("M93 233 Q108 211 125 139 L130 240 L78 274Z",D);
            Path("M-169 132 Q-102 122 -83 73 Q-83 115 -40 114 Q-35 144 16 151 Q46 129 36 76 Q71 156 137 155 L130 201 L-180 188Z",p.Shade);
            Path("M-85 81 Q-78 131 -31 131 Q-26 149 24 161 L39 185 Q18 170 8 168 Q-52 180 -84 159Z",p.Shade);
            Path("M-185 90 Q-122 -33 26 -6 Q-74 -2 -111 60Z",L);
            if(id==13||id==12||id==15){
                Path("M-100 97 C-61 75 -34 76 -8 81 L-17 90 Q-59 88 -95 105Z",L);
                Path("M-8 91 L0 80 L17 82 L12 94Z",L);
            }else{
                Path("M-104 89 Q-76 67 -33 67 Q-28 68 -31 73 L-37 81 Q-70 80 -101 96Z",L);
                Path("M-23 68 L-5 68 Q-3 69 -6 73 L-12 81 L-30 81Z",L);
            }
            Pop();
            Path(fore,null,I,4.9);
            // Fold lines on the side locks.
            Path("M-110 209 Q-101 206 -96 196 M101 212 L108 205",null,I,3.5);
            if(id==15||id==5||id==2)Path("M-127 124 Q-107 129 -95 116 M87 170 L108 189",null,I,3.7);
        }
    }
}
