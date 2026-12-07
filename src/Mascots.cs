using System;
using System.Collections.Generic;
using System.Drawing;

namespace Duo
{
    internal static partial class Alien
    {
        // Original 32-cell pixel art. Spaces leave the Windows desktop visible.
        static readonly string[] Camera = {
            "         @@@@@@@@@@@@@@",
            "        @SSSSSSSSSSSSSg@",
            "        @S............g@",
            "        @S..gggggggg..g@",
            "        @S.gg@@@@@@gg.g@",
            "        @S.g@@rrrr@@g.g@",
            "        @S.g@rrRRrr@g.g@",
            "        @S.g@rRRRRr@g.g@",
            "        @S.g@rRY*Rr@g.g@",
            "        @S.g@rRRRRr@g.g@",
            "        @S.g@rrRRrr@g.g@",
            "        @S.g@@rrrr@@g.g@",
            "        @S.gg@@@@@@gg.g@",
            "        @S..gggggggg..g@",
            "        @S............g@",
            "        @SSSSSSSSSSSSSg@",
            "        @Sggggggggggggg@",
            "        @Sg.g.g.g.g.g.g@",
            "        @Sgg.g.g.g.g.gg@",
            "        @Sg.g.g.g.g.g.g@",
            "        @Sgg.g.g.g.g.gg@",
            "        @S............g@",
            "        @S............g@",
            "        @SSgggggggggggg@",
            "         @@@@@@@@@@@@@@"
        };
        static readonly string[] Cat = {
            "      @@             @@",
            "     @PP@           @PP@",
            "     @PkP@         @PkP@",
            "     @PkkP@@@@@@@@@PkkP@",
            "     @PvPPPPPPPPPPPPPvv@",
            "     @PPPPPPvvvvvPPPPPv@",
            "    @PPPPPPPPvvvPPPPPPPv@",
            "    @PP@@@@@@@@@@@@@@PPv@",
            "   @PP@..............@PPv@",
            "   @PP@..............@PPv@",
            "   @PP@..............@PPv@",
            "   @PP@..............@PPv@",
            " SSSPP@..............@PPvSSS",
            "   @PP@@@@@@@@@@@@@@@@PPv@",
            "  SS@PPPPPPPPkkPPPPPPPvv@SS",
            "    @vPPPPPPPPvPPPPPPPvv@",
            "     @@vvvvvvvvvvvvvvv@@",
            "        @@@@SSSS@@@@       @@",
            "         @PPPSPPPv@       @PP@",
            "        @PPPPSSPPPvv@     @vP@",
            "        @PPPPSSPPPvv@    @vP@",
            "        @PvvPSSPvvPv@@@@@vP@",
            "        @PvvPPPPvvPvvvvvvv@",
            "        @PPP@@@@PPP@@@@@@@",
            "       @SSPP@  @PPSS@",
            "        @@@@    @@@@"
        };
        static readonly Dictionary<char,Brush> VariantColors = new Dictionary<char,Brush> {
            {'@',Ink}, {'.',Visor}, {'S',Brushes.LightSlateGray}, {'g',Brushes.DimGray},
            {'r',LensRim}, {'R',LensRed}, {'Y',LensCore}, {'*',Brushes.LightYellow},
            {'P',Brushes.Thistle}, {'v',Brushes.SlateBlue}, {'k',Brushes.LightCoral}
        };
        internal static void DrawShip(Graphics g, int x, int frame, Reading left, Reading right, DateTime now)
        {
            // A stepped glass canopy with the original two-tone pilot visible inside.
            int y = frame % 10 < 5 ? 0 : 2;
            g.FillRectangle(Ink,x+33,y+9,30,3);
            g.FillRectangle(Brushes.CadetBlue,x+24,y+12,48,6);
            g.FillRectangle(Brushes.CadetBlue,x+18,y+18,60,24);
            g.FillRectangle(Visor,x+24,y+18,48,21);
            g.FillRectangle(Brushes.PaleTurquoise,x+27,y+15,9,3);
            Draw(g,x+32,y+14,1,frame,left,right,now,false);
            g.FillRectangle(Ink,x+12,y+39,72,6);
            g.FillRectangle(Ink,x+3,y+45,90,12);
            g.FillRectangle(Brushes.LightSteelBlue,x+9,y+45,78,3);
            g.FillRectangle(Brushes.SlateGray,x+6,y+48,84,6);
            g.FillRectangle(Ink,x+15,y+57,66,6);
            g.FillRectangle(Brushes.CadetBlue,x+24,y+60,48,3);
            g.FillRectangle(LeftLight,x+20,y+49,7,3);
            g.FillRectangle(Brushes.PaleTurquoise,x+45,y+49,6,3);
            g.FillRectangle(RightLight,x+69,y+49,7,3);
            int flame = frame % 4 < 2 ? 9 : 5;
            foreach (int jet in ShipJets)
            {
                g.FillRectangle(Brushes.DarkCyan,x+jet,y+63,9,flame);
                g.FillRectangle(Brushes.Aquamarine,x+jet+3,y+63,3,flame+3);
            }
        }
        static readonly int[] ShipJets = { 29, 58 };
        internal static void DrawFlare(Graphics g, int x, int step)
        {
            // One slow build-up in brightness before the camera disappears.
            int radius = 2 + step;
            g.FillRectangle(LensRed,x+47-radius,24,2*radius+3,3);
            g.FillRectangle(LensRed,x+47,24-radius,3,2*radius+3);
            int core = step >= 6 ? 7 : 3;
            g.FillRectangle(step >= 8 ? Brushes.LightYellow : LensCore,x+49-core/2,26-core/2,core,core);
        }
        internal static void DrawClaws(Graphics g, int x, int offset)
        {
            // Pairs of nicks remain at the surface coordinates where the paws slipped.
            foreach (int side in PawPositions)
            {
                for (int y = 59; y < offset+59; y += 14)
                {
                    int length = Math.Min(9,offset+59-y);
                    g.FillRectangle(Brushes.DarkSlateGray,x+side,y,2,length);
                    g.FillRectangle(Brushes.SlateGray,x+side+4,y+1,2,length);
                }
                g.FillRectangle(Brushes.Thistle,x+side-2,offset+54,10,6);
                g.FillRectangle(Brushes.GhostWhite,x+side,offset+51,2,6);
                g.FillRectangle(Brushes.GhostWhite,x+side+4,offset+50,2,6);
            }
        }
        static readonly int[] PawPositions = { 15, 68 };
        static void DrawVariant(Graphics g, int x, int y, int s, int frame, Reading left, Reading right,
            DateTime now, bool paused, string mascot)
        {
            bool camera = mascot == "hal";
            string[] mask = camera ? Camera : Cat;
            for (int row = 0; row < mask.Length; row++)
                for (int col = 0; col < mask[row].Length; col++)
                {
                    char cell = mask[row][col];
                    if (cell != ' ') g.FillRectangle(VariantColors[cell], x+col*s, y+row*s, s, s);
                }
            if (camera)
            {
                if (paused || frame % 23 == 21) g.FillRectangle(LensRim,x+14*s,y+7*s,4*s,3*s);
                else if (left.Working(now) || right.Working(now))
                    g.FillRectangle(frame % 6 < 3 ? LensCore : Brushes.LightYellow,x+15*s,y+8*s,2*s,s);
                if (!paused && (left.Alert || right.Alert)) {
                    g.FillRectangle(LensCore,x+16*s,y+6*s,s,3*s);
                    g.FillRectangle(LensCore,x+16*s,y+10*s,s,s);
                }
                Beacon(g,x+10*s,y+22*s,s,LeftLight,left,now,paused);
                Beacon(g,x+20*s,y+22*s,s,RightLight,right,now,paused);
            }
            else
            {
                Eye(g,x+8*s,y+9*s,s,frame,LeftLight,left,now,paused,false);
                Eye(g,x+16*s,y+9*s,s,frame,RightLight,right,now,paused,false);
                Beacon(g,x+6*s,y+4*s,s,LeftLight,left,now,paused);
                Beacon(g,x+21*s,y+4*s,s,RightLight,right,now,paused);
            }
        }
    }
}
