using System;

namespace CAmod.Utilities
{
    internal static class InterceptPrediction
    {
        // |relativePosition + targetVelocity * t| = projectileSpeed * t.
        // Returns the earliest nonnegative intercept under constant velocities.
        internal static bool TryTime(double x, double y, double vx, double vy, double speed, out double time)
        {
            time = 0;
            if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(vx)
                || !double.IsFinite(vy) || !double.IsFinite(speed) || speed <= 1e-6) return false;
            double c = x * x + y * y;
            if (c <= 1e-12) return true;
            double velocitySquared = vx * vx + vy * vy;
            double a = velocitySquared - speed * speed;
            double b = 2 * (x * vx + y * vy);
            if (Math.Abs(a) <= 1e-9 * Math.Max(1, velocitySquared + speed * speed))
            {
                if (Math.Abs(b) <= 1e-12) return false;
                time = -c / b;
                return double.IsFinite(time) && time >= 0;
            }
            double discriminant = b * b - 4 * a * c;
            double tolerance = 1e-12 * (b * b + Math.Abs(4 * a * c) + 1);
            if (discriminant < -tolerance) return false;
            // Stable quadratic formula: avoid cancellation between b and sqrt(discriminant).
            double q = -.5 * (b + Math.CopySign(Math.Sqrt(Math.Max(0, discriminant)), b));
            double first = q / a;
            double second = Math.Abs(q) > 1e-20 ? c / q : -b / (2 * a);
            time = double.PositiveInfinity;
            if (first >= 0 && double.IsFinite(first)) time = first;
            if (second >= 0 && double.IsFinite(second)) time = Math.Min(time, second);
            return double.IsFinite(time);
        }
    }
}
