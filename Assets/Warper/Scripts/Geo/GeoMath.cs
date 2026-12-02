using System;
using UnityEngine;

namespace Warper.Geo
{
    /// <summary>Double-precision vector in Earth's right-handed frame (x: 0°N 0°E, y: 0°N 90°E, z: north pole).</summary>
    public struct Vec3d
    {
        public double x, y, z;
        public Vec3d(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }

        public static Vec3d operator +(Vec3d a, Vec3d b) => new Vec3d(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vec3d operator -(Vec3d a, Vec3d b) => new Vec3d(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vec3d operator *(Vec3d a, double s) => new Vec3d(a.x * s, a.y * s, a.z * s);
        public static double Dot(Vec3d a, Vec3d b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vec3d Cross(Vec3d a, Vec3d b) => new Vec3d(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public double Length => Math.Sqrt(x * x + y * y + z * z);
        public Vec3d Normalized { get { double l = Length; return l > 1e-12 ? this * (1.0 / l) : this; } }

        public static Vec3d FromLatLon(double lat, double lon)
        {
            double la = lat * Math.PI / 180, lo = lon * Math.PI / 180;
            return new Vec3d(Math.Cos(la) * Math.Cos(lo), Math.Cos(la) * Math.Sin(lo), Math.Sin(la));
        }

        public void ToLatLon(out double lat, out double lon)
        {
            lat = Math.Asin(Math.Max(-1, Math.Min(1, z))) * 180 / Math.PI;
            lon = Math.Atan2(y, x) * 180 / Math.PI;
        }

        /// <summary>Unity is left-handed and y-up; swapping y and z keeps east counter-clockwise seen from above.</summary>
        public Vector3 ToUnity() => new Vector3((float)x, (float)z, (float)y);
        public static Vec3d FromUnity(Vector3 v) => new Vec3d(v.x, v.z, v.y);
    }

    /// <summary>Double-precision rotation quaternion in the right-handed Earth frame.</summary>
    public struct QuatD
    {
        public double w, x, y, z;
        public QuatD(double w, double x, double y, double z) { this.w = w; this.x = x; this.y = y; this.z = z; }
        public static readonly QuatD Identity = new QuatD(1, 0, 0, 0);

        public static QuatD AxisAngle(Vec3d axis, double degrees)
        {
            axis = axis.Normalized;
            double h = degrees * Math.PI / 360.0, s = Math.Sin(h);
            return new QuatD(Math.Cos(h), axis.x * s, axis.y * s, axis.z * s);
        }

        public static QuatD FromTo(Vec3d a, Vec3d b)
        {
            a = a.Normalized; b = b.Normalized;
            double d = Vec3d.Dot(a, b);
            if (d > 0.9999999) return Identity;
            var c = Vec3d.Cross(a, b);
            if (c.Length < 1e-9) c = Math.Abs(a.x) < 0.9 ? Vec3d.Cross(a, new Vec3d(1, 0, 0)) : Vec3d.Cross(a, new Vec3d(0, 1, 0));
            return AxisAngle(c, Math.Acos(Math.Max(-1, Math.Min(1, d))) * 180 / Math.PI);
        }

        public static QuatD operator *(QuatD a, QuatD b) => new QuatD(
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z,
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
            a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x,
            a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w);

        public QuatD Conjugate => new QuatD(w, -x, -y, -z);

        public Vec3d Rotate(Vec3d v)
        {
            var p = this * new QuatD(0, v.x, v.y, v.z) * Conjugate;
            return new Vec3d(p.x, p.y, p.z);
        }

        public static QuatD Slerp(QuatD a, QuatD b, double t)
        {
            double d = a.w * b.w + a.x * b.x + a.y * b.y + a.z * b.z;
            if (d < 0) { b = new QuatD(-b.w, -b.x, -b.y, -b.z); d = -d; }
            QuatD r;
            if (d > 0.9995)
                r = new QuatD(a.w + (b.w - a.w) * t, a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
            else
            {
                double th = Math.Acos(d), s = Math.Sin(th);
                double wa = Math.Sin((1 - t) * th) / s, wb = Math.Sin(t * th) / s;
                r = new QuatD(wa * a.w + wb * b.w, wa * a.x + wb * b.x, wa * a.y + wb * b.y, wa * a.z + wb * b.z);
            }
            double l = Math.Sqrt(r.w * r.w + r.x * r.x + r.y * r.y + r.z * r.z);
            return new QuatD(r.w / l, r.x / l, r.y / l, r.z / l);
        }

        /// <summary>Converts to a Unity rotation acting on Unity-space vectors (see Vec3d.ToUnity).</summary>
        public Quaternion ToUnity()
        {
            var ex = Rotate(new Vec3d(1, 0, 0)).ToUnity();
            var ey = Rotate(new Vec3d(0, 0, 1)).ToUnity(); // Unity up = Earth z
            var ez = Rotate(new Vec3d(0, 1, 0)).ToUnity(); // Unity forward = Earth y
            return Quaternion.LookRotation(ez, ey);
        }
    }

    public static class GeoText
    {
        public static string LatLon(double lat, double lon)
        {
            while (lon > 180) lon -= 360;
            while (lon < -180) lon += 360;
            return $"{Math.Abs(lat):0}°{(lat >= 0 ? "N" : "S")} {Math.Abs(lon):0}°{(lon >= 0 ? "E" : "W")}";
        }

        public static string Ma(float ma)
        {
            if (ma <= 0.0001f) return "Present day";
            if (ma < 1f) return $"{ma * 1000f:0} thousand years ago";
            return ma < 10 ? $"{ma:0.0} million years ago" : $"{ma:0} million years ago";
        }
    }
}
