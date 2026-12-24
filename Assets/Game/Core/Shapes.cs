using System.Numerics;

namespace BallGame.Core
{
    public enum ShapeKind { Sphere, Capsule, Box }
    public enum Touch { Hazard, Floor, Bumper,
        /// <summary>Throws the ball into the air.</summary>
        Launch,
        /// <summary>Makes the ball fast. It is only a place, not a solid.</summary>
        Dash,
        /// <summary>Loose things that fly away when the ball hits them.</summary>
        Loose }

    /// <summary>A moving solid. Capsules lie along their local X axis.</summary>
    public struct Shape
    {
        public ShapeKind Kind;
        public Touch Touch;
        public Vector3 P, PrevP;
        public Quaternion Q, PrevQ;
        /// <summary>Box half sizes, or capsule half length in X.</summary>
        public Vector3 Half;
        public float R;
        public bool On, HasPrev;

        public void Set(Vector3 p, Quaternion q)
        {
            if (HasPrev) { PrevP = P; PrevQ = Q; } else { PrevP = p; PrevQ = q; HasPrev = true; }
            if ((p - PrevP).LengthSquared() > 1f) { PrevP = p; PrevQ = q; }   // wrapped around, not a real move
            P = p; Q = q;
        }

        /// <summary>Tests a ball. n points from the shape to the ball, depth is the overlap.</summary>
        public bool Hit(Vector3 c, float r, out Vector3 n, out float depth, out Vector3 at)
        {
            n = Vector3.UnitY; depth = 0; at = c;
            var d = c - P;
            float bound = Half.X + Half.Y + Half.Z + R + r;
            if (d.LengthSquared() > bound * bound) return false;
            Vector3 q;
            float rr = r;
            if (Kind == ShapeKind.Sphere) { q = P; rr += R; }
            else
            {
                var inv = Quaternion.Conjugate(Q);
                var l = M.Rot(inv, d);
                if (Kind == ShapeKind.Capsule)
                {
                    q = P + M.Rot(Q, new Vector3(M.Clamp(l.X, -Half.X, Half.X), 0, 0));
                    rr += R;
                }
                else
                {
                    var k = new Vector3(M.Clamp(l.X, -Half.X, Half.X), M.Clamp(l.Y, -Half.Y, Half.Y), M.Clamp(l.Z, -Half.Z, Half.Z));
                    if (k == l)
                    {
                        // Centre is inside the box: leave by the nearest face, preferring the top of floors.
                        float dx = Half.X - M.Abs(l.X), dy = Half.Y - M.Abs(l.Y), dz = Half.Z - M.Abs(l.Z);
                        Vector3 ln; float m;
                        if (Touch == Touch.Floor) { ln = Vector3.UnitY; m = Half.Y - l.Y; }
                        else if (dx < dy && dx < dz) { ln = new Vector3(l.X < 0 ? -1 : 1, 0, 0); m = dx; }
                        else if (dz < dy) { ln = new Vector3(0, 0, l.Z < 0 ? -1 : 1); m = dz; }
                        else { ln = new Vector3(0, l.Y < 0 ? -1 : 1, 0); m = dy; }
                        n = M.Rot(Q, ln); depth = r + m; at = c; return true;
                    }
                    q = P + M.Rot(Q, k);
                }
            }
            var e = c - q;
            float dist2 = e.LengthSquared();
            if (dist2 >= rr * rr) return false;
            float dist = M.Sqrt(dist2);
            n = dist > 1e-5f ? e / dist : Vector3.UnitY;
            depth = rr - dist;
            at = c - n * r;
            return true;
        }

        /// <summary>The free space between this shape and a ball. Below zero they touch.</summary>
        public float Gap(Vector3 c, float r)
        {
            var d = c - P; if (Kind == ShapeKind.Sphere) return d.Length() - R - r; var l = M.Rot(Quaternion.Conjugate(Q), d);
            if (Kind == ShapeKind.Capsule) return (l - new Vector3(M.Clamp(l.X, -Half.X, Half.X), 0, 0)).Length() - R - r;
            return (l - new Vector3(M.Clamp(l.X, -Half.X, Half.X), M.Clamp(l.Y, -Half.Y, Half.Y), M.Clamp(l.Z, -Half.Z, Half.Z))).Length() - r;
        }
        public Vector3 VelocityAt(Vector3 p, float dt)
        {
            if (!HasPrev) return Vector3.Zero;
            var local = M.Rot(Quaternion.Conjugate(Q), p - P);
            var before = PrevP + M.Rot(PrevQ, local);
            return (p - before) / dt;
        }
    }
}
