using System;
using System.Threading.Tasks;
// The Liquid Metal Dock app icon, raytraced point by point:
// a glossy molten chrome dock bar with three floating liquid-metal droplets inside an obsidian glass squircle.
public static class Ico
{
    struct V
    {
        public double X, Y, Z;
        public V(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static V operator +(V a, V b) { return new V(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static V operator *(V a, double k) { return new V(a.X * k, a.Y * k, a.Z * k); }
        public double Dot(V b) { return X * b.X + Y * b.Y + Z * b.Z; }
        public V Unit() { double l = Math.Sqrt(Dot(this)); return l < 1e-12 ? new V(0, 0, 1) : this * (1 / l); }
    }

    static double Clamp(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    static double Step(double a, double b, double v) { v = Clamp((v - a) / (b - a)); return v * v * (3 - 2 * v); }
    static V Mix(V a, V b, double k) { return a * (1 - k) + b * k; }
    static V C(int rgb) { Func<int, double> f = c => Math.Pow(c / 255.0, 2.2); return new V(f(rgb >> 16 & 255), f(rgb >> 8 & 255), f(rgb & 255)); }
    static double RoundBox(double x, double y, double hw, double hh, double r)
    {
        double ax = Math.Abs(x) - hw + r, ay = Math.Abs(y) - hh + r;
        return Math.Sqrt(Math.Max(ax, 0) * Math.Max(ax, 0) + Math.Max(ay, 0) * Math.Max(ay, 0)) + Math.Min(Math.Max(ax, ay), 0) - r;
    }
    static double Circle(double x, double y, double cx, double cy, double r)
    {
        double dx = x - cx, dy = y - cy;
        return Math.Sqrt(dx * dx + dy * dy) - r;
    }

    static double Shape(double x, double y, bool small)
    {
        // Sleek curved molten chrome dock pill at bottom
        double barY = small ? .31 : .30;
        double wave = small ? 0 : .032 * Math.Cos(x * 3.1);
        double bar = RoundBox(x, y - barY + wave, small ? .60 : .59, small ? .135 : .118, small ? .135 : .118);

        // Three distinct floating liquid-metal droplets hovering above the dock bar
        double dropL = Circle(x, y, -.39, small ? -.10 : -.11, small ? .122 : .115);
        double dropM = Circle(x, y, 0.0, small ? -.20 : -.22, small ? .175 : .168);
        double dropR = Circle(x, y, .39, small ? -.10 : -.11, small ? .122 : .115);

        return Math.Min(Math.Min(bar, dropM), Math.Min(dropL, dropR));
    }

    // Studio chrome environment map: crisp softbox overhead, ice-cyan left rim, cool violet-blue right bounce, dark horizon band
    static V Sky(V n)
    {
        double band = Math.Sin(n.Y * 4.2 + n.X * 1.4);
        var dark = C(0x0B1020);
        var mid = C(0x8CA2C4);
        var bright = C(0xF6FAFF);
        var c = Mix(dark, mid, Step(-.85, .35, n.Y));
        c = Mix(c, bright, Step(.18, .72, n.Y));
        // Classic liquid-chrome horizon reflection band
        c = Mix(c, C(0x161E34), .75 * (1 - Step(0, .28, Math.Abs(n.Y + .16))));
        c = c + C(0xE8F3FF) * (.55 * Step(.45, .98, band) * Step(-.6, .8, n.Z));
        // Subtle cyan and violet iridescent studio lights
        c = c + C(0x52E2FF) * (.68 * Step(.35, .95, -n.X) * Step(-.4, .6, n.Y));
        c = c + C(0x9A6BFF) * (.56 * Step(.35, .95, n.X) * Step(-.8, .2, -n.Y));
        // Overhead softbox window
        c = c + new V(1, 1, 1) * (1.55 * Step(.48, .66, n.Y) * Step(-.05, .28, n.Z));
        return c;
    }

    static V Ground(double x, double y)
    {
        var c = Mix(C(0x1A2034), C(0x06070B), Step(-1.0, .85, y));
        // Subtle radial ambient glow behind the chrome dock & droplets
        c = c + C(0x2890D8) * (.32 * Math.Exp(-(x * x * 2.1 + (y + .06) * (y + .06) * 3.2)));
        c = c + C(0x7048FF) * (.22 * Math.Exp(-((x - .55) * (x - .55) + (y - .55) * (y - .55)) * 3.0));
        c = c + C(0x2EE0FF) * (.18 * Math.Exp(-((x + .55) * (x + .55) + (y + .50) * (y + .50)) * 3.0));
        return c;
    }

    const int M = 640;
    static double[] Heights(bool small)
    {
        double rMax = .19;
        var h = new double[M * M];
        Parallel.For(0, M, j =>
        {
            double y = j * 2.0 / (M - 1) - 1;
            for (int i = 0; i < M; i++)
            {
                double x = i * 2.0 / (M - 1) - 1;
                double d = -Shape(x, y, small);
                double t = Clamp(d / rMax);
                h[j * M + i] = rMax * Math.Sqrt(1 - (1 - t) * (1 - t));
            }
        });
        for (int k = 0; k < 6; k++)
        {
            int side = k % 2 == 0 ? 1 : M;
            var o = new double[M * M];
            const int w = 4;
            Parallel.For(0, M, j =>
            {
                for (int i = w; i < M - w; i++)
                {
                    int at = side == 1 ? j * M + i : i * M + j;
                    double v = 0;
                    for (int q = -w; q <= w; q++) v += h[at + q * side];
                    o[at] = v / (2 * w + 1);
                }
            });
            h = o;
        }
        return h;
    }

    static double At(double[] h, double x, double y)
    {
        double a = (x + 1) / 2 * (M - 1), b = (y + 1) / 2 * (M - 1);
        int i = (int)a, j = (int)b;
        if (i < 0 || j < 0 || i > M - 2 || j > M - 2) return 0;
        a -= i; b -= j;
        int p = j * M + i;
        return (h[p] * (1 - a) + h[p + 1] * a) * (1 - b) + (h[p + M] * (1 - a) + h[p + M + 1] * a) * b;
    }

    public static byte[] Draw(int n)
    {
        bool small = n <= 32;
        double edge = small ? .99 : .96;
        double zoom = small ? 1.08 : 1.0;
        int fine = n <= 48 ? 10 : n <= 128 ? 6 : 3;
        var px = new byte[n * n * 4];
        var h = Heights(small);
        V keyLight = new V(-.42, .72, .56).Unit();
        V rimLight = new V(.50, -.70, .48).Unit();

        Parallel.For(0, n, j =>
        {
            for (int i = 0; i < n; i++)
            {
                double red = 0, green = 0, blue = 0, all = 0;
                for (int b = 0; b < fine; b++)
                    for (int a = 0; a < fine; a++)
                    {
                        double x = (i + (a + .5) / fine) / n * 2 - 1;
                        double y = (j + (b + .5) / fine) / n * 2 - 1;
                        double q = Math.Pow(Math.Pow(Math.Abs(x / edge), 5) + Math.Pow(Math.Abs(y / edge), 5), .2);
                        if (q > 1) continue;

                        var c = Ground(x, y);
                        double u = x / zoom, v = y / zoom;
                        double d = Shape(u, v, small);

                        // Crisp metallic bezel highlight on the squircle border
                        if (!small)
                        {
                            double border = Step(.978, .986, q);
                            double sheen = .14 + .45 * Step(.4, -1, y + x * .32) + .18 * Step(-.3, 1, y - x * .4);
                            c = c + C(0xD4E6FF) * (border * sheen);
                        }

                        // Soft drop shadow + subtle cyan/silver bounce below the liquid metal dock
                        c = c * (1 - .58 * Step(.14, -.04, Shape(u, v - .085, small)));
                        c = c + C(0x4FC8FF) * (.22 * Math.Exp(-Math.Max(0, d) * 14));

                        if (d < 0)
                        {
                            const double e = .004;
                            double gx = (At(h, u + e, v) - At(h, u - e, v)) / (2 * e);
                            double gy = (At(h, u, v + e) - At(h, u, v - e)) / (2 * e);
                            var m = new V(-gx, gy, .68).Unit(); // flipped Y for lighting
                            var mirror = new V(2 * m.Z * m.X, 2 * m.Z * m.Y, 2 * m.Z * m.Z - 1);

                            // True liquid mercury / chrome look: high reflectivity, crisp Fresnel, glossy dual specular
                            double fres = Math.Pow(1 - m.Z, 1.5);
                            var chrome = Sky(mirror);
                            var baseTint = Mix(C(0x3D4960), C(0xEFF5FF), Step(-.75, .7, m.Y));
                            var metal = Mix(baseTint, chrome, .76 + .20 * fres);
                            metal = metal + new V(1, 1, 1) * (1.8 * Math.Pow(Math.Max(0, mirror.Dot(keyLight)), 48));
                            metal = metal + C(0x88E8FF) * (.75 * Math.Pow(Math.Max(0, mirror.Dot(rimLight)), 16));
                            c = Mix(c, metal, Step(0, -.007, d));
                        }

                        red += c.X; green += c.Y; blue += c.Z; all++;
                    }
                if (all == 0) continue;
                int o = (j * n + i) * 4;
                Func<double, byte> say = l =>
                {
                    l /= all;
                    l = l * (1 + l * .14) / (1 + l * .22);
                    return (byte)Math.Round(255 * Clamp(Math.Pow(l, 1 / 2.2)));
                };
                px[o] = say(blue);
                px[o + 1] = say(green);
                px[o + 2] = say(red);
                px[o + 3] = (byte)Math.Round(255 * all / (fine * fine));
            }
        });
        return px;
    }
}
