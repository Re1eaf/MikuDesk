using System;
using System.Windows.Media;
namespace MikuDesk
{
    internal sealed partial class PlushPattern
    {
        // Local (0,0) is the top left of AE layer 12/018. The elbow at
        // (48,98) and its mirror must stay inside an uninterrupted colour field.
        void Mitten(bool left){
            if(!left){Move(274,0);Scale(-1,1);}
            P("M8 114 C-6 131 6 155 19 155 Q28 145 45 142 L57 123Z",Hand,4.5);
            const string sleeve="M97 47 L79 35 Q73 31 69 36 Q47 58 5 119 L40 146 Q56 125 75 105Z";
            Path(sleeve,B);ClipTo(sleeve);
            Path("M62 29 L31 60 L77 99 L104 42Z",A);
            Path("M30 62 L79 102",null,p.Trim,5);
            Path("M-4 111 L40 151 L53 136 L9 97Z",id==4||id==2?K:A);
            Path("M0 105 L48 143",null,id==1||id==4||id==8||id==15?R:G,6.5);
            if(id==5||id==12||id==13){
                Path("M-2 118 L6 103 Q19 99 20 112 Q33 111 33 125 Q47 123 45 136 L40 153Z",Milk);
            }
            if(id==15){
                Path("M33 64 L72 96",null,R,5);
                Path("M39 57 L78 89",null,G,4);
            }
            Pop();Path(sleeve,null,I,4.6);
            Pop(left?0:2);
        }
        void Boot(bool left){
            if(!left){Move(274,0);Scale(-1,1);}
            const string shoe="M19 155 Q32 140 61 142 L98 187 Q31 212 20 187 Q12 171 19 155Z";
            Brush toe=id==2||id==4||id==15?K:id==5||id==13?Milk:id==6?R:B;
            Path(shoe,K);ClipTo(shoe);
            Path("M9 135 C62 131 76 172 62 202 H13Z",toe);
            Path("M10 175 Q24 199 68 185 V210 H13Z",id==2||id==4||id==15?B:p.Trim);
            if(id==1||id==2||id==3||id==4||id==5)Paw(41,173,12,-14,id==2||id==4?Pink:id==5?R:Milk);
            else if(id==13)Flake(41,172,12,D,3.4);
            else if(id==14||id==12)Star(40,174,11,G,18);
            else if(id==15)Path("M16 172 L28 183 M32 161 L47 178",null,left?R:G,5);
            else {Line(32,161,44,166,Milk,4);Line(28,168,40,173,Milk,4);}
            Pop();Path(shoe,null,I,4.6);Pop(left?0:2);
        }

        void Outfit(){
            Mitten(true);Mitten(false);
            Boot(true);Boot(false);
            P("M45 143 L73 132 H199 L233 144 Q222 145 201 171 Q179 198 156 196 H118 Q92 195 74 167 Q54 143 45 143Z",K);
            Path("M56 146 Q67 144 83 168 Q97 190 115 189 H159 Q181 188 193 170 Q209 148 218 147",null,id==2||id==15?H:R,6.3);
            // Wide backing and high collar cover the entire stretch seam under the chin.
            P("M90 37 Q103 3 137 3 Q171 3 185 37 L201 105 Q209 124 220 139 Q184 167 170 172 L137 162 L104 172 Q89 161 60 138 L72 112Z",A);
            bool sweet=id>=8&&id<=11;
            if(sweet){
                P("M75 106 L99 87 H175 L201 106 L216 134 Q219 151 198 148 Q193 164 174 157 Q163 175 137 163 Q111 175 100 157 Q80 164 75 148 Q56 150 58 134Z",B,4.3);
                P("M100 89 Q137 99 174 90 L187 137 Q166 150 137 147 Q108 150 87 137Z",Milk,3.8);
                Path("M92 130 Q137 144 182 130",null,p.Trim,5.3);
                P("M90 35 Q81 47 97 60 Q95 78 116 73 Q137 91 157 73 Q178 78 177 60 Q193 47 184 35 L138 14Z",Milk,4);
                Bow(137,66,.72,R,G);
                switch(id){
                    case 8: BerryPin(137,109,.61,0);break;
                    case 9: Lemon(137,108,18,13);break;
                    case 10: Caramel(137,109,.45);break;
                    case 11: TeaLeaf(136,111,.59,-27);break;
                }
                return;
            }
            switch(id){
                case 1:
                    Path("M137 56 V157",null,B,4);
                    Path("M77 136 Q99 151 110 152 M164 152 Q180 150 197 136",null,B,6);
                    P("M89 34 Q75 66 105 79 Q124 83 137 54 Q149 83 169 79 Q197 66 185 34 L137 12Z",B);
                    Bow(137,72,.81,R,Milk);
                    Dot(137,104,5,R);Dot(137,124,5,R);
                    Flower(177,122,12,B,G,9,2.2);break;
                case 2:
                    Path("M127 64 Q111 111 130 157 H149 Q163 113 148 64Z",Milk);
                    P("M92 31 Q80 44 73 68 L112 102 L136 71 L163 102 L201 68 Q194 33 181 30Z",K);
                    Path("M87 49 Q134 75 187 49 L186 64 Q135 88 88 64Z",R,I,3.5);
                    Bell(137,79,15);
                    Path("M78 131 L100 138 M174 138 L196 131",null,H,6);
                    break;
                case 3:
                    P("M84 66 Q101 70 106 94 L166 94 Q174 70 190 67 L197 91 Q180 112 189 139 Q134 158 86 139 Q95 111 77 90Z",B);
                    Dot(106,104,6,R,I,3);Dot(168,104,6,R,I,3);
                    Path("M113 116 H161 L158 132 Q134 144 116 132Z",R,I,3.5);
                    Bow(137,61,.71,Sun,K);
                    break;
                case 4:
                    P("M89 36 Q137 58 185 36 L190 60 Q136 76 84 60Z",B);
                    Path("M137 68 V154 M71 131 L102 151 M172 151 L203 131",null,B,5.6);
                    for(int j=0;j<3;j++){
                        double y=83+25*j;Line(120,y,154,y,K,5.5);Dot(120,y,5,B,K,2.6);Dot(154,y,5,B,K,2.6);
                    }
                    Dot(137,59,9,R,I,3);break;
                case 5:
                    Path("M64 136 Q104 114 177 44 L191 52 Q132 120 94 147Z",R,I,3.4);
                    Path("M88 43 Q117 94 197 134 L181 146 Q97 104 81 58Z",B,I,3.4);
                    P("M77 105 Q138 119 196 105 L204 128 Q137 143 70 128Z",R,4);
                    Path("M75 116 Q137 132 200 116",null,Sun,5);
                    Bow(138,119,.67,B,Sun);
                    Bell(137,67,13.7);break;
                case 6:
                    Path("M136 66 V161",null,I,3);
                    P("M89 36 Q69 49 78 78 Q91 96 137 65 Q176 96 197 78 Q209 52 185 36Z",R);
                    Path("M78 113 L109 121 Q106 146 91 138 Q74 134 78 113Z M196 113 L165 121 Q168 146 183 138 Q200 134 196 113Z",B,I,3.3);
                    Dot(136,86,5,Milk,I,2.4);Dot(136,111,5,Milk,I,2.4);Dot(136,135,5,Milk,I,2.4);break;
                case 7:
                    P("M89 35 Q135 50 185 35 L207 93 L137 138 L67 93Z",Milk);
                    Path("M87 59 L80 89 L137 122 L194 89 L185 58",null,B,5);
                    P("M100 38 L135 91 L174 38Z",B,3.8);
                    P("M132 83 L113 135 L137 151 L158 135 L142 83Z",G);
                    Bow(137,82,.72,G,Milk);break;
                case 12:
                    Path("M137 63 V156",null,K,4);
                    P("M90 35 Q79 55 92 68 L114 86 L137 55 L164 86 L186 65 Q194 55 184 35Z",Milk);
                    for(int j=0;j<3;j++)Dot(137,86+24*j,5,R);
                    Moon(176,119,15,R,-15,0);Star(101,118,12,R,18);break;
                case 13:
                    P("M85 36 Q137 55 189 36 Q211 65 216 98 L200 107 L168 86 L136 137 L106 86 L78 105 L57 98 Q63 65 85 36Z",B);
                    Path("M82 46 Q82 61 101 60 Q108 74 123 67 Q136 78 152 67 Q169 73 174 60 Q197 61 194 46",null,Milk,14);
                    P("M137 49 L157 69 L137 94 L117 69Z",R,3.8);Spark(137,68,12,Milk);
                    Flake(99,122,15,R,3.6);Flake(175,122,15,R,3.6);break;
                case 14:
                    P("M91 38 Q70 74 67 111 L103 100 L137 149 L171 100 L206 111 Q205 72 184 38Z",B);
                    P("M90 36 L108 81 L137 61 L166 81 L184 36Z",R,3.8);
                    Bow(137,67,.87,H,R);Star(137,103,15,G,-11);
                    Path("M74 129 L98 142 M176 142 L200 129",null,R,5);break;
                default:
                    Path("M92 32 L137 144 L181 32Z",H,I,4);
                    P("M92 35 L122 65 L114 91 L137 146 L84 92 L96 77 L78 72Z",B);
                    P("M182 35 L152 65 L160 91 L137 146 L190 92 L178 77 L196 72Z",B);
                    Path("M70 128 L100 143",null,R,6);Path("M174 143 L204 128",null,G,6);
                    Box(118,52,38,18,7,K,I,3.6);
                    Box(126,58,9,6,0,R);Box(139,58,9,6,0,G);
                    break;
            }
        }
    }
}
