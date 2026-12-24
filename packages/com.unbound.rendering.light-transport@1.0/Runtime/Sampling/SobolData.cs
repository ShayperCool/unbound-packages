namespace UnityEngine.Rendering.Sampling
{
    public static class SobolData
    {
        public const uint SobolDims = 1024;
        public const uint SobolSize = 52;

        public static readonly uint[] SobolMatrices = BuildSobolMatrices();

        private static uint[] BuildSobolMatrices()
        {
            var matrices = new uint[SobolDims * SobolSize];

            // Dimension 0: Van der Corput radical inverse (2^(31 - bit) for bits 0..31).
            for (int bit = 0; bit < 32; bit++)
                matrices[bit] = 1u << (31 - bit);

            // Dimensions 1..1023: primitive polynomials over GF(2) ordered by degree.
            int dim = 1;
            for (int degree = 1; degree <= 13 && dim < (int)SobolDims; degree++)
            {
                uint order = (1u << degree) - 1u;
                uint[] primeFactors = FactorDistinctPrimes(order);
                uint minPoly = (1u << degree) | 1u;
                uint maxPoly = (1u << (degree + 1)) - 1u;

                for (uint poly = minPoly; poly <= maxPoly && dim < (int)SobolDims; poly += 2u)
                {
                    if (!IsPrimitivePolynomial(poly, degree, order, primeFactors))
                        continue;

                    int baseOffset = dim * (int)SobolSize;

                    // Initial odd direction numbers m_k in [1, 2^k), scaled to 32-bit fixed point.
                    for (int k = 0; k < degree; k++)
                    {
                        uint halfRange = 1u << k;
                        uint m = k == 0
                            ? 1u
                            : ((((uint)(dim * 1315423911u + k * 2654435761u) % halfRange) << 1) | 1u);
                        matrices[baseOffset + k] = m << (31 - k);
                    }

                    // Sobol direction-number recurrence for remaining 32-bit entries.
                    for (int k = degree; k < 32; k++)
                    {
                        uint prev = matrices[baseOffset + k - degree];
                        uint v = prev ^ (prev >> degree);
                        for (int i = 1; i < degree; i++)
                        {
                            if (((poly >> (degree - i)) & 1u) != 0u)
                                v ^= matrices[baseOffset + k - i];
                        }
                        matrices[baseOffset + k] = v;
                    }

                    dim++;
                }
            }

            return matrices;
        }

        private static uint[] FactorDistinctPrimes(uint n)
        {
            var tmp = new uint[16];
            int count = 0;
            uint x = n;
            for (uint p = 2u; p * p <= x; p++)
            {
                if (x % p == 0u)
                {
                    tmp[count++] = p;
                    while (x % p == 0u)
                        x /= p;
                }
            }
            if (x > 1u)
                tmp[count++] = x;

            var result = new uint[count];
            for (int i = 0; i < count; i++)
                result[i] = tmp[i];
            return result;
        }

        private static bool IsPrimitivePolynomial(uint poly, int degree, uint order, uint[] primeFactors)
        {
            if (degree == 1)
                return poly == 3u;

            if (PolyPowXMod(order, poly, degree) != 1u)
                return false;

            for (int i = 0; i < primeFactors.Length; i++)
            {
                if (PolyPowXMod(order / primeFactors[i], poly, degree) == 1u)
                    return false;
            }
            return true;
        }

        private static uint PolyPowXMod(uint exp, uint modPoly, int degree)
        {
            uint result = 1u;
            uint baseVal = 2u; // polynomial x
            while (exp != 0u)
            {
                if ((exp & 1u) != 0u)
                    result = PolyMulMod(result, baseVal, modPoly, degree);
                baseVal = PolyMulMod(baseVal, baseVal, modPoly, degree);
                exp >>= 1;
            }
            return result;
        }

        private static uint PolyMulMod(uint a, uint b, uint modPoly, int degree)
        {
            uint res = 0u;
            uint highBit = 1u << degree;
            while (b != 0u)
            {
                if ((b & 1u) != 0u)
                    res ^= a;
                a <<= 1;
                if ((a & highBit) != 0u)
                    a ^= modPoly;
                b >>= 1;
            }
            return res;
        }
    }
}
