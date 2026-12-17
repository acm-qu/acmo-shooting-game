using UnityEngine;

// Damped spring: x'' + 2*zeta*omega*x' + omega^2*(x - target) = 0
// Step() uses the exact (analytic) solution over dt, holding target constant during the frame,
// so it never goes unstable or changes feel with frame rate.
//   omega: natural frequency in rad/s (higher = faster response)
//   zeta:  damping ratio. < 1 underdamped (overshoots and wobbles), = 1 critical, > 1 overdamped (slow, no overshoot)
public struct Spring
{
    public float x;   // current value
    public float v;   // current velocity

    public void Step(float target, float omega, float zeta, float dt)
    {
        float e0 = x - target;
        float v0 = v;
        float e, ve;

        if (zeta > 1.0001f) // overdamped: two real decaying modes
        {
            float s = Mathf.Sqrt(zeta * zeta - 1f);
            float r1 = -omega * (zeta - s);
            float r2 = -omega * (zeta + s);
            float c2 = (v0 - r1 * e0) / (r2 - r1);
            float c1 = e0 - c2;
            float k1 = Mathf.Exp(r1 * dt), k2 = Mathf.Exp(r2 * dt);
            e = c1 * k1 + c2 * k2;
            ve = c1 * r1 * k1 + c2 * r2 * k2;
        }
        else if (zeta < 0.9999f) // underdamped: decaying oscillation
        {
            float a = zeta * omega;
            float wd = omega * Mathf.Sqrt(1f - zeta * zeta);
            float b = (v0 + a * e0) / wd;
            float k = Mathf.Exp(-a * dt), c = Mathf.Cos(wd * dt), sn = Mathf.Sin(wd * dt);
            e = k * (e0 * c + b * sn);
            ve = k * (v0 * c - (a * b + wd * e0) * sn);
        }
        else // critically damped
        {
            float k = Mathf.Exp(-omega * dt);
            float b = v0 + omega * e0;
            e = (e0 + b * dt) * k;
            ve = (v0 - omega * b * dt) * k;
        }

        x = target + e;
        v = ve;
    }
}
