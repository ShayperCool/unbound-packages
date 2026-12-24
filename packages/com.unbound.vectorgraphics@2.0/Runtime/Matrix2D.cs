// Clean-room Unbound VectorGraphics Matrix2D (MIT License)
using System;
using System.Globalization;
using UnityEngine;

namespace Unity.VectorGraphics
{
    public struct Matrix2D
    {
        public float m00;
        public float m01;
        public float m02;
        public float m10;
        public float m11;
        public float m12;

        private static readonly Matrix2D s_Zero = new Matrix2D
        {
            m00 = 0f, m01 = 0f, m02 = 0f,
            m10 = 0f, m11 = 0f, m12 = 0f
        };

        private static readonly Matrix2D s_Identity = new Matrix2D
        {
            m00 = 1f, m01 = 0f, m02 = 0f,
            m10 = 0f, m11 = 1f, m12 = 0f
        };

        public static Matrix2D zero => s_Zero;
        public static Matrix2D identity => s_Identity;

        public Matrix2D(Vector2 column0, Vector2 column1, Vector2 column2)
        {
            m00 = column0.x;
            m10 = column0.y;
            m01 = column1.x;
            m11 = column1.y;
            m02 = column2.x;
            m12 = column2.y;
        }

        public float this[int row, int column]
        {
            get => this[row + column * 2];
            set => this[row + column * 2] = value;
        }

        public float this[int index]
        {
            get
            {
                switch (index)
                {
                    case 0: return m00;
                    case 1: return m10;
                    case 2: return m01;
                    case 3: return m11;
                    case 4: return m02;
                    case 5: return m12;
                    default: throw new IndexOutOfRangeException("Invalid Matrix2D index.");
                }
            }
            set
            {
                switch (index)
                {
                    case 0: m00 = value; break;
                    case 1: m10 = value; break;
                    case 2: m01 = value; break;
                    case 3: m11 = value; break;
                    case 4: m02 = value; break;
                    case 5: m12 = value; break;
                    default: throw new IndexOutOfRangeException("Invalid Matrix2D index.");
                }
            }
        }

        public Vector2 GetColumn(int index)
        {
            switch (index)
            {
                case 0: return new Vector2(m00, m10);
                case 1: return new Vector2(m01, m11);
                case 2: return new Vector2(m02, m12);
                default: throw new IndexOutOfRangeException("Invalid Matrix2D column index.");
            }
        }

        public void SetColumn(int index, Vector2 column)
        {
            switch (index)
            {
                case 0: m00 = column.x; m10 = column.y; break;
                case 1: m01 = column.x; m11 = column.y; break;
                case 2: m02 = column.x; m12 = column.y; break;
                default: throw new IndexOutOfRangeException("Invalid Matrix2D column index.");
            }
        }

        public Vector3 GetRow(int index)
        {
            switch (index)
            {
                case 0: return new Vector3(m00, m01, m02);
                case 1: return new Vector3(m10, m11, m12);
                default: throw new IndexOutOfRangeException("Invalid Matrix2D row index.");
            }
        }

        public void SetRow(int index, Vector3 row)
        {
            switch (index)
            {
                case 0: m00 = row.x; m01 = row.y; m02 = row.z; break;
                case 1: m10 = row.x; m11 = row.y; m12 = row.z; break;
                default: throw new IndexOutOfRangeException("Invalid Matrix2D row index.");
            }
        }

        public Vector2 MultiplyPoint(Vector2 point)
        {
            return new Vector2(
                m00 * point.x + m01 * point.y + m02,
                m10 * point.x + m11 * point.y + m12);
        }

        public Vector2 MultiplyVector(Vector2 vector)
        {
            return new Vector2(
                m00 * vector.x + m01 * vector.y,
                m10 * vector.x + m11 * vector.y);
        }

        public Matrix2D Inverse()
        {
            float det = m00 * m11 - m01 * m10;
            if (Mathf.Abs(det) <= 1e-12f)
            {
                return s_Zero;
            }

            float invDet = 1f / det;
            Matrix2D inv;
            inv.m00 = m11 * invDet;
            inv.m01 = -m01 * invDet;
            inv.m10 = -m10 * invDet;
            inv.m11 = m00 * invDet;
            inv.m02 = -(inv.m00 * m02 + inv.m01 * m12);
            inv.m12 = -(inv.m10 * m02 + inv.m11 * m12);
            return inv;
        }

        public static Matrix2D Translate(Vector2 vector)
        {
            Matrix2D m = s_Identity;
            m.m02 = vector.x;
            m.m12 = vector.y;
            return m;
        }

        public static Matrix2D Scale(Vector2 vector)
        {
            Matrix2D m = s_Zero;
            m.m00 = vector.x;
            m.m11 = vector.y;
            return m;
        }

        public static Matrix2D RotateLH(float angleRadians)
        {
            float c = Mathf.Cos(angleRadians);
            float s = Mathf.Sin(angleRadians);
            Matrix2D m;
            m.m00 = c;
            m.m01 = s;
            m.m02 = 0f;
            m.m10 = -s;
            m.m11 = c;
            m.m12 = 0f;
            return m;
        }

        public static Matrix2D RotateRH(float angleRadians)
        {
            float c = Mathf.Cos(angleRadians);
            float s = Mathf.Sin(angleRadians);
            Matrix2D m;
            m.m00 = c;
            m.m01 = -s;
            m.m02 = 0f;
            m.m10 = s;
            m.m11 = c;
            m.m12 = 0f;
            return m;
        }

        public static Matrix2D SkewX(float angleRadians)
        {
            Matrix2D m = s_Identity;
            m.m01 = Mathf.Tan(angleRadians);
            return m;
        }

        public static Matrix2D SkewY(float angleRadians)
        {
            Matrix2D m = s_Identity;
            m.m10 = Mathf.Tan(angleRadians);
            return m;
        }

        public static Matrix2D operator *(Matrix2D lhs, Matrix2D rhs)
        {
            Matrix2D res;
            res.m00 = lhs.m00 * rhs.m00 + lhs.m01 * rhs.m10;
            res.m01 = lhs.m00 * rhs.m01 + lhs.m01 * rhs.m11;
            res.m02 = lhs.m00 * rhs.m02 + lhs.m01 * rhs.m12 + lhs.m02;
            res.m10 = lhs.m10 * rhs.m00 + lhs.m11 * rhs.m10;
            res.m11 = lhs.m10 * rhs.m01 + lhs.m11 * rhs.m11;
            res.m12 = lhs.m10 * rhs.m02 + lhs.m11 * rhs.m12 + lhs.m12;
            return res;
        }

        public static Vector2 operator *(Matrix2D lhs, Vector2 vector)
        {
            return lhs.MultiplyPoint(vector);
        }

        public static bool operator ==(Matrix2D lhs, Matrix2D rhs)
        {
            return lhs.GetColumn(0) == rhs.GetColumn(0) &&
                   lhs.GetColumn(1) == rhs.GetColumn(1) &&
                   lhs.GetColumn(2) == rhs.GetColumn(2);
        }

        public static bool operator !=(Matrix2D lhs, Matrix2D rhs)
        {
            return !(lhs == rhs);
        }

        public override bool Equals(object other)
        {
            if (!(other is Matrix2D rhs))
                return false;
            return m00.Equals(rhs.m00) && m01.Equals(rhs.m01) && m02.Equals(rhs.m02) &&
                   m10.Equals(rhs.m10) && m11.Equals(rhs.m11) && m12.Equals(rhs.m12);
        }

        public override int GetHashCode()
        {
            return GetColumn(0).GetHashCode() ^
                   (GetColumn(1).GetHashCode() << 2) ^
                   (GetColumn(2).GetHashCode() >> 2);
        }

        public override string ToString()
        {
            return ToString("F5");
        }

        public string ToString(string format)
        {
            var inv = CultureInfo.InvariantCulture;
            return string.Format(
                inv,
                "{0}\t{1}\t{2}\n{3}\t{4}\t{5}",
                m00.ToString(format, inv),
                m01.ToString(format, inv),
                m02.ToString(format, inv),
                m10.ToString(format, inv),
                m11.ToString(format, inv),
                m12.ToString(format, inv));
        }
    }
}
