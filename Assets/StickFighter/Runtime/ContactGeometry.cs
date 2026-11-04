using System;
using UnityEngine;

namespace StickFighter
{
    public static class ContactGeometry
    {
        // Sweep a circle against a capsule: strip plus circular end caps. All coordinates are in world XY.
        public static bool Sweep(Vector2 from, Vector2 to, Vector2 a, Vector2 b, float radius, out float time)
        {
            time = 0f;
            if (!Finite(from.x) || !Finite(from.y) || !Finite(to.x) || !Finite(to.y)
                || !Finite(a.x) || !Finite(a.y) || !Finite(b.x) || !Finite(b.y) || !Finite(radius) || radius < 0f) return false;
            double dx = to.x - from.x, dy = to.y - from.y, ax = b.x - a.x, ay = b.y - a.y;
            double length = Math.Sqrt(ax * ax + ay * ay);
            double nearest = length < 1e-8 ? 0 : Math.Max(0, Math.Min(1, ((from.x-a.x)*ax+(from.y-a.y)*ay)/(length*length)));
            double sx = from.x - a.x - ax * nearest, sy = from.y - a.y - ay * nearest;
            if (sx*sx+sy*sy <= (double)radius*radius) return true;
            double best = 2;
            Circle(from.x-a.x, from.y-a.y, dx, dy, radius, ref best);
            Circle(from.x-b.x, from.y-b.y, dx, dy, radius, ref best);
            if (length > 1e-8)
            {
                double ux = ax/length, uy = ay/length, normalStart = (from.x-a.x)*(-uy)+(from.y-a.y)*ux;
                double normalTravel = dx*(-uy)+dy*ux;
                if (Math.Abs(normalTravel) > 1e-10)
                    for (int side=-1;side<=1;side+=2)
                    {
                        double t=(side*radius-normalStart)/normalTravel;
                        double along=(from.x-a.x+dx*t)*ux+(from.y-a.y+dy*t)*uy;
                        if (t>=0 && t<=1 && along>=0 && along<=length) best=Math.Min(best,t);
                    }
            }
            if (best > 1) return false;
            time=(float)best; return true;
        }
        private static void Circle(double x,double y,double dx,double dy,double radius,ref double best)
        {
            double aa=dx*dx+dy*dy;
            if (aa<1e-12) return;
            double bb=2*(x*dx+y*dy),cc=x*x+y*y-radius*radius,disc=bb*bb-4*aa*cc;
            if (disc<0) return;
            double t=(-bb-Math.Sqrt(disc))/(2*aa);
            if(t>=0 && t<=1)best=Math.Min(best,t);
        }
        private static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
    }
}
