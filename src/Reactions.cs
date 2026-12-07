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
            if (mascot == "hal")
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
                // A terminal unfolds in front of the robot; the caret and its hands alternate.
                g.FillRectangle(Ink,6,19,20,7);
                g.FillRectangle(Visor,7,20,18,5);
                g.FillRectangle(light,9,21,2,1); g.FillRectangle(light,10,22,2,1);
                g.FillRectangle(Brushes.Ivory,13,22,2+frame%7,1);
                g.FillRectangle(LeftLight,5,23+frame%2,3,2);
                g.FillRectangle(RightLight,24,24-frame%2,3,2);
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
                // The speaker grille becomes a moving spectrum.
                g.FillRectangle(Visor,9,16,14,6);
                for (int i=0;i<6;i++)
                {
                    int height = 1+Math.Abs(4-(frame+2*i)%9);
                    g.FillRectangle(i%2 == 0 ? LensRed : LensCore,10+2*i,21-height,1,height);
                }
            }
            else if (!alert)
            {
                int glint = Math.Abs(3-frame%7);
                g.FillRectangle(LensRim,14,7,4,3);
                g.FillRectangle(LensCore,14+glint,8,1,1);
            }
        }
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
                g.FillRectangle(Ink,5,21,21,5);
                g.FillRectangle(Brushes.SlateBlue,6,22,19,3);
                for (int i=0;i<5;i++)
                    g.FillRectangle(i == frame%5 ? light : Brushes.Thistle,7+i*3,23,2,1);
                g.FillRectangle(Brushes.GhostWhite,9,19+frame%2,3,3);
                g.FillRectangle(Brushes.GhostWhite,19,20-frame%2,3,3);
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
