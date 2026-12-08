using System;
using System.Drawing;

namespace Duo
{
    internal static partial class Alien
    {
        internal static void DrawReaction(Graphics g, int x, int y, int scale, int frame, string mascot,
            Reading claude, Reading codex, DateTime now)
        {
            var left = claude.State(now);
            var right = codex.State(now);
            bool incoming = left == PetActivity.Receiving || right == PetActivity.Receiving;
            bool working = left == PetActivity.Working || right == PetActivity.Working;
            bool fromLeft = incoming ? left == PetActivity.Receiving && claude.PromptAt >= codex.PromptAt :
                left == PetActivity.Working;
            Brush light = fromLeft ? LeftLight : RightLight;
            int bob = (claude.Working(now) || codex.Working(now)) ? (frame % 6)/3 : (frame % 12)/6;
            var state = g.Save();
            g.TranslateTransform(x,y + bob*scale);
            g.ScaleTransform(scale,scale);
            if (left == PetActivity.Waiting || right == PetActivity.Waiting)
                WaitingReaction(g,frame,mascot,left == PetActivity.Waiting ? LeftLight : RightLight);
            else if (mascot == "hal")
                CameraReaction(g,frame,incoming,working,light,claude.Alert || codex.Alert);
            else if (mascot == "byte")
                CatReaction(g,frame,incoming,working,light,fromLeft);
            else
                RobotReaction(g,frame,incoming,working,light,fromLeft);
            g.Restore(state);
        }

        static void Packet(Graphics g,int x,int y,Brush light)
        {
            g.FillRectangle(Ink,x,y,7,5);
            g.FillRectangle(light,x+1,y+1,5,3);
            g.FillRectangle(Visor,x+1,y+1,1,1);
            g.FillRectangle(Visor,x+2,y+2,3,1);
            g.FillRectangle(Visor,x+5,y+1,1,1);
        }
        static void WaitingReaction(Graphics g,int frame,string mascot,Brush signal)
        {
            int lift = frame % 12 < 6 ? 0 : 1;
            if (mascot == "hal")
            {
                g.FillRectangle(Brushes.DarkGoldenrod,13,6,6,5);
                g.FillRectangle(LensCore,14,7,4,3);
                g.FillRectangle(Brushes.LightYellow,15+lift,8,1,1);
            }
            else
            {
                int y = 12 - lift;
                Brush arm = mascot == "byte" ? Brushes.Thistle : LeftLight;
                g.FillRectangle(Ink,0,y,6,10);
                g.FillRectangle(arm,1,y+1,4,7);
                g.FillRectangle(arm,4,y+8,4,3);
                g.FillRectangle(mascot == "byte" ? Brushes.LightCoral : Brushes.Ivory,2,y+3,2,2);
            }
            // A speech bubble gives the waiting pose a distinct silhouette, even with a quota alert.
            g.FillRectangle(Ink,24,1+lift,8,7);
            g.FillRectangle(signal,25,2+lift,6,5);
            g.FillRectangle(Ink,26,7+lift,2,2);
            g.FillRectangle(Visor,27,3+lift,2,1);
            g.FillRectangle(Visor,28,4+lift,1,1);
            g.FillRectangle(Visor,27,6+lift,1,1);
        }
        internal static Rectangle BubbleBounds(int x,int frame,Reading left,Reading right,DateTime now)
        {
            int bob = (left.Working(now) || right.Working(now)) ? (frame%6)/3 : (frame%12)/6;
            return new Rectangle(x+24*3,(bob+1+(frame%12 < 6 ? 0 : 1))*3,8*3,8*3);
        }
        internal static void Celebrate(Graphics g,int x,int frame,string mascot)
        {
            var state = g.Save();
            g.TranslateTransform(x,0);
            g.ScaleTransform(3,3);
            int beat = (frame/2)%4;
            if (mascot == "hal")
            {
                g.FillRectangle(LensRim,13,5,7,7);
                g.FillRectangle(LensCore,14,7+beat/2,5,Math.Max(1,4-beat));
            }
            else if (mascot == "byte")
            {
                g.FillRectangle(Brushes.SlateBlue,5,22,22,3);
                g.FillRectangle(Brushes.Thistle,3-beat,20,8,3);
                g.FillRectangle(Brushes.Thistle,21,20,8+beat,3);
                g.FillRectangle(Brushes.Ivory,2-beat,20,3,2);
                g.FillRectangle(Brushes.Ivory,26+beat,20,3,2);
            }
            else
            {
                g.FillRectangle(RightLight,25,12,3,8);
                g.FillRectangle(RightLight,20,10,8,3);
                g.FillRectangle(Brushes.Ivory,19,10,3,2);
            }
            g.FillRectangle(Brushes.PaleTurquoise,24+beat,4,2,2);
            g.FillRectangle(Brushes.Gold,5-beat,6,2,2);
            g.Restore(state);
        }
        internal static void RenewHand(Graphics g,int x,int y,int frame,bool left)
        {
            int rise = (frame%8)*2;
            Brush glow = left ? LeftLight : RightLight;
            g.FillRectangle(glow,x,y-rise,3,6);
            g.FillRectangle(glow,x-2,y+2-rise,7,2);
            g.FillRectangle(Brushes.Ivory,x+6,y-4-rise,2,2);
        }
        static void Keyboard(Graphics g,int frame,Brush caseColor,Brush light,Brush leftHand,Brush rightHand)
        {
            g.FillRectangle(Ink,3,19,26,8);
            g.FillRectangle(caseColor,4,20,24,6);
            int pressed = frame % 8;
            for (int row=0; row<2; row++)
                for (int col=0; col<7; col++)
                    g.FillRectangle((col+3*row)%8 == pressed ? light : Brushes.Gainsboro,5+col*3+row,21+row*2,2,1);
            g.FillRectangle(Brushes.LightSlateGray,11,25,9,1);
            g.FillRectangle(leftHand,6+frame%3,17+frame%2,4,3);
            g.FillRectangle(rightHand,20-frame%3,18-frame%2,4,3);
        }
        static void RobotReaction(Graphics g,int frame,bool incoming,bool working,Brush light,bool fromLeft)
        {
            if (incoming)
            {
                int step = frame % 8;
                Packet(g,fromLeft ? -7+step : 32-step,1+step/2,light);
                g.FillRectangle(light,fromLeft ? 6 : 23,4,2,1);
            }
            else if (working)
            {
                Keyboard(g,frame,Visor,light,LeftLight,RightLight);
            }
            else
            {
                // A slow scan travels between the antennae.
                int scan = Math.Abs(5-frame%11);
                g.FillRectangle(Visor,12,7,8,2);
                g.FillRectangle(Brushes.PaleTurquoise,13+scan,7,2,1);
            }
        }
        static void CameraReaction(Graphics g,int frame,bool incoming,bool working,Brush light,bool alert)
        {
            if (incoming)
            {
                int r = 4+frame%4;
                g.FillRectangle(LensRed,16-r,8,2,2);
                g.FillRectangle(LensRed,16+r-2,8,2,2);
                g.FillRectangle(light,15,8-r,3,1);
                g.FillRectangle(LensCore,15,7,3,3);
            }
            else if (working)
            {
                // Three layers of nodes on a projected panel; a signal travels along one path.
                g.FillRectangle(Ink,3,14,26,12);
                g.FillRectangle(Visor,4,15,24,10);
                int phase = frame%12;
                int input = phase < 6 ? 17 : 22, hidden = 16+3*((frame/4)%3), output = phase < 6 ? 22 : 17;
                foreach (int y in NetworkEnds)
                    foreach (int mid in NetworkMiddle)
                    {
                        g.DrawLine(Pens.SlateGray,6,y,15,mid);
                        g.DrawLine(Pens.SlateGray,15,mid,25,y);
                    }
                foreach (int y in NetworkEnds) { g.FillRectangle(LensRed,5,y-1,3,3); g.FillRectangle(LensRed,24,y-1,3,3); }
                foreach (int y in NetworkMiddle) g.FillRectangle(LensCore,14,y-1,3,2);
                int n = phase%6;
                int px = phase < 6 ? 6+9*n/5 : 15+10*n/5;
                int py = phase < 6 ? input+(hidden-input)*n/5 : hidden+(output-hidden)*n/5;
                g.FillRectangle(Brushes.LightYellow,px-1,py-1,2,2);
            }
            else if (!alert)
            {
                int glint = Math.Abs(3-frame%7);
                g.FillRectangle(LensRim,14,7,4,3);
                g.FillRectangle(LensCore,14+glint,8,1,1);
            }
        }
        static readonly int[] NetworkEnds = { 17,22 }, NetworkMiddle = { 16,19,22 };
        static void CatReaction(Graphics g,int frame,bool incoming,bool working,Brush light,bool fromLeft)
        {
            if (incoming)
            {
                int ear = fromLeft ? 6 : 21;
                g.FillRectangle(Brushes.Thistle,ear,0,2,3);
                int signal = fromLeft ? -1 : 28;
                int bounce = frame%6 < 3 ? 0 : 2;
                g.FillRectangle(light,signal,2+bounce,2,4);
                g.FillRectangle(light,signal,7+bounce,2,1);
            }
            else if (working)
            {
                Keyboard(g,frame,Brushes.SlateBlue,light,Brushes.GhostWhite,Brushes.GhostWhite);
            }
            else
            {
                // A drowsy blink and a slowly curling tail tip.
                int lift = Math.Abs(2-frame%5);
                g.FillRectangle(Brushes.SlateBlue,27,17-lift,2,3);
                g.FillRectangle(Brushes.Thistle,26,16-lift,3,2);
                if (frame%16 >= 12)
                {
                    g.FillRectangle(Visor,8,9,12,3);
                    g.FillRectangle(LeftLight,8,11,4,1);
                    g.FillRectangle(RightLight,16,11,4,1);
                }
            }
        }
    }
}
