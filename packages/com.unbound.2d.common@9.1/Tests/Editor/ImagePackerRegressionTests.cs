using System;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor.U2D.Common;
using UnityEngine;

namespace Unbound.Common2D.Tests.Editor
{
    [TestFixture]
    public class ImagePackerRegressionTests
    {
        [Test]
        public void Pack_MultiScale120PlusRects_NoOverlap_RespectsPadding_And_CompactPOTBounds()
        {
            // Deterministic multi-scale atlas with >120 rects spanning large UI panels,
            // medium square icons, tall bars, and tiny thin slivers.
            var rects = new RectInt[124];
            rects[0] = new RectInt(0, 0, 578, 313);
            rects[1] = new RectInt(0, 0, 568, 315);
            rects[2] = new RectInt(0, 0, 567, 292);
            rects[3] = new RectInt(0, 0, 373, 441);
            rects[4] = new RectInt(0, 0, 371, 423);
            rects[5] = new RectInt(0, 0, 357, 354);
            rects[6] = new RectInt(0, 0, 356, 329);
            rects[7] = new RectInt(0, 0, 329, 305);
            rects[8] = new RectInt(0, 0, 306, 305);
            rects[9] = new RectInt(0, 0, 305, 298);
            rects[10] = new RectInt(0, 0, 247, 247);
            rects[11] = new RectInt(0, 0, 226, 344);
            rects[12] = new RectInt(0, 0, 305, 246);
            rects[13] = new RectInt(0, 0, 287, 251);
            rects[14] = new RectInt(0, 0, 208, 242);
            rects[15] = new RectInt(0, 0, 252, 198);
            rects[16] = new RectInt(0, 0, 222, 222);
            rects[17] = new RectInt(0, 0, 219, 221);
            // Thin slivers that previously caused first-fit packers to stuff narrow top-row gaps
            rects[18] = new RectInt(0, 0, 188, 5);
            rects[19] = new RectInt(0, 0, 153, 6);
            rects[20] = new RectInt(0, 0, 25, 10);

            uint rng = 0x51C3A92Du;
            for (int i = 21; i < rects.Length; i++)
            {
                rng = rng * 1664525u + 1013904223u;
                int w = 16 + (int)((rng >> 16) % 140);
                rng = rng * 1664525u + 1013904223u;
                int h = 12 + (int)((rng >> 16) % 130);
                rects[i] = new RectInt(0, 0, w, h);
            }

            const int padding = 4;
            ImagePacker.Pack(rects, padding, out RectInt[] packed, out int outW, out int outH, requireSquarePOT: false);

            Assert.That(packed, Is.Not.Null);
            Assert.That(packed.Length, Is.EqualTo(rects.Length));
            Assert.That(outW, Is.GreaterThan(0));
            Assert.That(outH, Is.GreaterThan(0));
            Assert.That(outW & (outW - 1), Is.EqualTo(0), "Packed width must be power of two.");
            Assert.That(outH & (outH - 1), Is.EqualTo(0), "Packed height must be power of two.");
            Assert.That(outW, Is.LessThanOrEqualTo(2048));
            Assert.That(outH, Is.LessThanOrEqualTo(2048));

            for (int i = 0; i < rects.Length; i++)
            {
                Assert.That(packed[i].width, Is.EqualTo(rects[i].width), $"Rect {i} width changed.");
                Assert.That(packed[i].height, Is.EqualTo(rects[i].height), $"Rect {i} height changed.");
                Assert.That(packed[i].xMin, Is.GreaterThanOrEqualTo(padding), $"Rect {i} violates left padding.");
                Assert.That(packed[i].yMin, Is.GreaterThanOrEqualTo(padding), $"Rect {i} violates bottom padding.");
                Assert.That(packed[i].xMax + padding, Is.LessThanOrEqualTo(outW), $"Rect {i} exceeds atlas width.");
                Assert.That(packed[i].yMax + padding, Is.LessThanOrEqualTo(outH), $"Rect {i} exceeds atlas height.");

                for (int j = i + 1; j < rects.Length; j++)
                {
                    bool separated =
                        packed[i].xMax + padding <= packed[j].xMin - padding ||
                        packed[j].xMax + padding <= packed[i].xMin - padding ||
                        packed[i].yMax + padding <= packed[j].yMin - padding ||
                        packed[j].yMax + padding <= packed[i].yMin - padding;
                    Assert.IsTrue(separated, $"Packed rects {i} ({packed[i]}) and {j} ({packed[j]}) overlap or violate padding {padding}.");
                }
            }

            // Verify determinism across repeated calls
            ImagePacker.Pack(rects, padding, out RectInt[] packedRepeat, out int outW2, out int outH2, requireSquarePOT: false);
            Assert.That(outW2, Is.EqualTo(outW));
            Assert.That(outH2, Is.EqualTo(outH));
            for (int i = 0; i < rects.Length; i++)
                Assert.That(packedRepeat[i], Is.EqualTo(packed[i]));
        }

        [Test]
        public void Pack_BestAreaFitStrip_AnchorsRowZeroBlocks_And_AvoidsStuffingRowZeroSliver()
        {
            // Regression test for first-fit max-side Blackpawn bug:
            // 1. Wide thin banners must not displace large square blocks out of row 0.
            // 2. Small thin slivers must prefer smaller leftover pockets over stuffing the
            //    narrow 21px vertical gap directly above a slightly shorter tall row-0 block.
            var rects = new[]
            {
                new RectInt(0, 0, 578, 313), // 0: row-0 anchor
                new RectInt(0, 0, 568, 315), // 1: slightly taller -> starts row 1
                new RectInt(0, 0, 567, 292), // 2: row-0 neighbor (21px shorter than rect 0)
                new RectInt(0, 0, 373, 441), // 3: row-2 anchor
                new RectInt(0, 0, 371, 423), // 4: row-2
                new RectInt(0, 0, 357, 354), // 5: row-2
                new RectInt(0, 0, 356, 329), // 6: row-2
                new RectInt(0, 0, 329, 305), // 7: fits tighter row-2 pocket under BAF
                new RectInt(0, 0, 306, 305), // 8: row-0
                new RectInt(0, 0, 305, 298), // 9: row-0
                new RectInt(0, 0, 247, 247), // 10: row-0 square anchor -> expected at (1792, 4)
                new RectInt(0, 0, 226, 344), // 11: row-3
                new RectInt(0, 0, 305, 246), // 12: row-1
                new RectInt(0, 0, 287, 251), // 13: row-1
                new RectInt(0, 0, 208, 242), // 14: row-2
                new RectInt(0, 0, 252, 198), // 15: row-1
                new RectInt(0, 0, 222, 222), // 16: row-1
                new RectInt(0, 0, 219, 221), // 17: row-1
                new RectInt(0, 0, 460, 28),  // 18: wide thin banner (high max-side, low area)
                new RectInt(0, 0, 188, 5),   // 19: thin separator sliver
                new RectInt(0, 0, 153, 6),   // 20: thin separator sliver
                new RectInt(0, 0, 25, 10),   // 21: small marker sliver
            };

            const int padding = 4;
            ImagePacker.Pack(rects, padding, out RectInt[] packed, out int outW, out int outH, requireSquarePOT: false);

            Assert.That(outW, Is.EqualTo(2048));
            Assert.That(outH, Is.EqualTo(2048));

            // Rect 10 (247x247) must stay anchored on row 0 rather than displaced by the wide thin banner
            Assert.That(packed[10].y, Is.EqualTo(padding), "Large square block should anchor in row 0.");
            Assert.That(packed[10].x, Is.EqualTo(1792), "Row 0 large blocks should pack contiguously without banner displacement.");

            // Small slivers must not be stuffed into the 21px vertical margin right above rect 2 (567x292)
            RectInt marginAboveRect2 = new RectInt(packed[2].x - padding, packed[2].yMax, packed[2].width + 2 * padding, 21);
            for (int i = 0; i < packed.Length; i++)
            {
                if (i == 2) continue;
                bool overlapsMargin =
                    packed[i].xMin < marginAboveRect2.xMax &&
                    packed[i].xMax > marginAboveRect2.xMin &&
                    packed[i].yMin < marginAboveRect2.yMax &&
                    packed[i].yMax > marginAboveRect2.yMin;
                Assert.IsFalse(overlapsMargin, $"Rect {i} ({packed[i]}) was stuffed into narrow vertical margin {marginAboveRect2} above rect 2.");
            }
        }

        [Test]
        public void Pack_EdgeCases_ZeroSize_TallNarrow_And_Overflow()
        {
            // Zero-sized rect with padding == 0
            ImagePacker.Pack(new[] { new RectInt(0, 0, 0, 0) }, 0, out RectInt[] zeroPacked, out int zw, out int zh, false);
            Assert.That(zeroPacked.Length, Is.EqualTo(1));
            Assert.That(zw, Is.GreaterThanOrEqualTo(1));
            Assert.That(zh, Is.GreaterThanOrEqualTo(1));

            // Tall narrow single rect
            ImagePacker.Pack(new[] { new RectInt(0, 0, 12, 500) }, 2, out RectInt[] tallPacked, out int tw, out int th, false);
            Assert.That(tw, Is.EqualTo(16));
            Assert.That(th, Is.EqualTo(512));
            Assert.That(tallPacked[0], Is.EqualTo(new RectInt(2, 2, 12, 500)));

            // Overflow guard
            Assert.Throws<ArgumentException>(() =>
                ImagePacker.Pack(new[] { new RectInt(0, 0, 1 << 30, 16) }, 0, out _, out _, out _, false));
        }

        [Test]
        public void PackBuffers_MultiRect_PixelFidelity_And_ClearPadding()
        {
            const int count = 6;
            var buffers = new NativeArray<Color32>[count];
            var widths = new int[count];
            var heights = new int[count];
            var packedBuffer = default(NativeArray<Color32>);

            try
            {
                for (int i = 0; i < count; i++)
                {
                    int w = 16 + i * 8;
                    int h = 12 + (count - i) * 6;
                    widths[i] = w;
                    heights[i] = h;
                    buffers[i] = new NativeArray<Color32>(w * h, Allocator.TempJob, NativeArrayOptions.ClearMemory);
                    var col = new Color32((byte)(40 + i * 30), (byte)(200 - i * 20), (byte)(50 + i * 15), 255);
                    for (int p = 0; p < w * h; p++)
                        buffers[i][p] = col;
                }

                const int padding = 4;
                ImagePacker.Pack(
                    buffers,
                    widths,
                    heights,
                    padding,
                    spriteSizeExpand: 0,
                    out packedBuffer,
                    out int outW,
                    out int outH,
                    out RectInt[] outRects,
                    out Vector2Int[] outUV,
                    requireSquarePOT: false);

                Assert.IsTrue(packedBuffer.IsCreated);
                Assert.That(outRects.Length, Is.EqualTo(count));
                Assert.That(outUV.Length, Is.EqualTo(count));

                for (int i = 0; i < count; i++)
                {
                    var expected = new Color32((byte)(40 + i * 30), (byte)(200 - i * 20), (byte)(50 + i * 15), 255);
                    RectInt r = outRects[i];
                    Assert.That(packedBuffer[r.y * outW + r.x], Is.EqualTo(expected));
                    Assert.That(packedBuffer[(r.yMax - 1) * outW + (r.xMax - 1)], Is.EqualTo(expected));
                    // Padding pixel directly outside each rect must stay transparent zero
                    Assert.That(packedBuffer[(r.y - 1) * outW + r.x].a, Is.EqualTo(0));
                    Assert.That(packedBuffer[r.yMax * outW + r.x].a, Is.EqualTo(0));
                }
            }
            finally
            {
                for (int i = 0; i < count; i++)
                {
                    if (buffers[i].IsCreated)
                        buffers[i].Dispose();
                }
                if (packedBuffer.IsCreated)
                    packedBuffer.Dispose();
            }
        }

        [Test]
        public void Pack_Dense23RectCharacterSheet_FitsIn1024x1024_WithoutSpillingTo2048()
        {
            // Dense 23-part character rig sheet (~69.5% of 1024x1024 with padding=4).
            // Guillotine-only BAF+SLAS fragments leftover pockets and spills into 1024x2048 (2x VRAM);
            // MaxRects fallback must pack all 23 sprites cleanly into 1024x1024 with zero overlap.
            var rects = new[]
            {
                new RectInt(0, 0, 340, 290),
                new RectInt(0, 0, 310, 260),
                new RectInt(0, 0, 280, 250),
                new RectInt(0, 0, 260, 240),
                new RectInt(0, 0, 250, 220),
                new RectInt(0, 0, 240, 210),
                new RectInt(0, 0, 230, 195),
                new RectInt(0, 0, 210, 185),
                new RectInt(0, 0, 195, 180),
                new RectInt(0, 0, 185, 165),
                new RectInt(0, 0, 175, 160),
                new RectInt(0, 0, 165, 150),
                new RectInt(0, 0, 155, 145),
                new RectInt(0, 0, 145, 140),
                new RectInt(0, 0, 140, 130),
                new RectInt(0, 0, 130, 125),
                new RectInt(0, 0, 125, 115),
                new RectInt(0, 0, 115, 110),
                new RectInt(0, 0, 110, 100),
                new RectInt(0, 0, 100, 95),
                new RectInt(0, 0, 95, 90),
                new RectInt(0, 0, 90, 80),
                new RectInt(0, 0, 80, 75),
            };

            const int padding = 4;
            ImagePacker.Pack(rects, padding, out RectInt[] packed, out int outW, out int outH, requireSquarePOT: false);

            Assert.That(outW, Is.EqualTo(1024), $"Expected 1024px atlas width, got {outW}x{outH}");
            Assert.That(outH, Is.EqualTo(1024), $"Expected 1024px atlas height (no 2048px spill), got {outW}x{outH}");
            Assert.That(packed.Length, Is.EqualTo(rects.Length));

            for (int i = 0; i < rects.Length; i++)
            {
                Assert.That(packed[i].width, Is.EqualTo(rects[i].width));
                Assert.That(packed[i].height, Is.EqualTo(rects[i].height));
                Assert.That(packed[i].xMin, Is.GreaterThanOrEqualTo(padding));
                Assert.That(packed[i].yMin, Is.GreaterThanOrEqualTo(padding));
                Assert.That(packed[i].xMax + padding, Is.LessThanOrEqualTo(outW));
                Assert.That(packed[i].yMax + padding, Is.LessThanOrEqualTo(outH));

                for (int j = i + 1; j < rects.Length; j++)
                {
                    bool separated =
                        packed[i].xMax + padding <= packed[j].xMin - padding ||
                        packed[j].xMax + padding <= packed[i].xMin - padding ||
                        packed[i].yMax + padding <= packed[j].yMin - padding ||
                        packed[j].yMax + padding <= packed[i].yMin - padding;
                    Assert.IsTrue(separated, $"Packed rects {i} ({packed[i]}) and {j} ({packed[j]}) overlap or violate padding {padding}.");
                }
            }

            // Determinism check
            ImagePacker.Pack(rects, padding, out RectInt[] packedRepeat, out int outW2, out int outH2, requireSquarePOT: false);
            Assert.That(outW2, Is.EqualTo(outW));
            Assert.That(outH2, Is.EqualTo(outH));
            for (int i = 0; i < rects.Length; i++)
                Assert.That(packedRepeat[i], Is.EqualTo(packed[i]));
        }

        [Test]
        public void Pack_LargeAreaExceedingSingleAxisCap_NonSquarePOT_DoesNotThrow()
        {
            // Area = 32768 * 32768 = 2^30 > k_MaxDimension (2^29), while both axes fit well within
            // k_MaxDimension. Must pack cleanly without passing 2D pixel area into 1D NextPowerOfTwo.
            var rects = new[] { new RectInt(0, 0, 32768, 32768) };
            ImagePacker.Pack(rects, 0, out RectInt[] packed, out int outW, out int outH, requireSquarePOT: false);

            Assert.That(outW, Is.EqualTo(32768));
            Assert.That(outH, Is.EqualTo(32768));
            Assert.That(packed.Length, Is.EqualTo(1));
            Assert.That(packed[0], Is.EqualTo(new RectInt(0, 0, 32768, 32768)));
        }

        [Test]
        public void Pack_UnpaddedAreaSort_LargerSquareAnchorsAheadOfSmallerWideBannerUnderPadding()
        {
            // Square sprite (197x198, unpadded area 39,006) has strictly larger unpadded area than
            // wide banner (322x120, unpadded area 38,640), even though padding=4 inflates the wide
            // banner's padded area (330*128 = 42,240) above the square's (205*206 = 42,230).
            // Sorting by unpadded sprite area must keep the larger square anchored at row 0,
            // matching the padding=0 control ordering.
            var rects = new[]
            {
                new RectInt(0, 0, 322, 120), // 0: smaller unpadded area, larger padded area at pad=4
                new RectInt(0, 0, 197, 198), // 1: larger unpadded area
            };

            const int padding = 4;
            ImagePacker.Pack(rects, padding, out RectInt[] packedPadded, out int outW, out int outH, requireSquarePOT: false);

            Assert.That((long)outW * outH, Is.EqualTo(512L * 512L), $"Expected minimal 262,144 px POT atlas, got {outW}x{outH}.");
            Assert.That(packedPadded[1].x, Is.EqualTo(padding), "Larger unpadded square must anchor at origin X.");
            Assert.That(packedPadded[1].y, Is.EqualTo(padding), "Larger unpadded square must anchor at origin Y ahead of smaller-area wide banner.");
            bool separatedPadded =
                packedPadded[0].xMin >= packedPadded[1].xMax + padding * 2 ||
                packedPadded[0].yMin >= packedPadded[1].yMax + padding * 2;
            Assert.IsTrue(separatedPadded, $"Wide banner {packedPadded[0]} must pack after square {packedPadded[1]} with padding {padding}.");

            // Control with padding=0: ordering must be identical.
            ImagePacker.Pack(rects, 0, out RectInt[] packedUnpadded, out _, out _, requireSquarePOT: false);
            Assert.That(packedUnpadded[1].x, Is.EqualTo(0));
            Assert.That(packedUnpadded[1].y, Is.EqualTo(0));
            bool separatedUnpadded =
                packedUnpadded[0].xMin >= packedUnpadded[1].xMax ||
                packedUnpadded[0].yMin >= packedUnpadded[1].yMax;
            Assert.IsTrue(separatedUnpadded, $"Control wide banner {packedUnpadded[0]} must pack after square {packedUnpadded[1]}.");
        }

        [Test]
        public void ImagePackNode_LazyBinaryTree_SelectsDistanceOptimalSplitAndReusesPool()
        {
            // Verify the lazy-split binary tree H/V distance crossover inside 512x512 after (220x190):
            // At w1=145, h1=120: right remaining dist^2 = (512-220-145)^2 + (512-120)^2 = 175,273
            //                  < top   remaining dist^2 = (512-145)^2 + (512-190-120)^2 = 175,493 -> H-split Right (220,0).
            // At w1=146, h1=120: right remaining dist^2 = 174,980 > top remaining dist^2 = 174,760 -> V-split Top (0,190).
            var packer = new ImagePackNode(new RectInt(0, 0, 512, 512));
            Assert.IsTrue(packer.Insert(220, 190, out RectInt a0));
            Assert.IsTrue(packer.Insert(145, 120, out RectInt a1));
            Assert.That(a0, Is.EqualTo(new RectInt(0, 0, 220, 190)));
            Assert.That(a1, Is.EqualTo(new RectInt(220, 0, 145, 120)));
            // H-split preserves full-width top child (0, 190, 512, 322), fitting a 350x55 rect.
            Assert.IsTrue(packer.Insert(350, 55, out RectInt a2));
            Assert.That(a2, Is.EqualTo(new RectInt(0, 190, 350, 55)));
            AssertNoOverlap(a0, a1);
            AssertNoOverlap(a0, a2);
            AssertNoOverlap(a1, a2);

            // Reset reuses the internal node pool cleanly without stale children.
            packer.Reset(new RectInt(0, 0, 512, 512));
            Assert.IsTrue(packer.Insert(220, 190, out RectInt b0));
            Assert.IsTrue(packer.Insert(146, 120, out RectInt b1));
            Assert.That(b0, Is.EqualTo(new RectInt(0, 0, 220, 190)));
            Assert.That(b1, Is.EqualTo(new RectInt(0, 190, 146, 120)));
            // V-split preserves full-height right child (220, 0, 292, 512), fitting a 50x350 rect.
            Assert.IsTrue(packer.Insert(50, 350, out RectInt b2));
            Assert.That(b2, Is.EqualTo(new RectInt(220, 0, 50, 350)));
            AssertNoOverlap(b0, b1);
            AssertNoOverlap(b0, b2);
            AssertNoOverlap(b1, b2);
        }

        private static RectInt[] BuildAsymmetricPairedRigRects(bool secondaryVariant, int scaleDiv = 1)
        {
            // Generic 23-part asymmetric character rig (wide torso, taller limb, medium appendages,
            // and small facial detail rects). Secondary variant has larger normal bounds on part 22.
            (int w, int h)[] baseSizes =
            {
                (2379, 733), (1214, 855), (1049, 698), (1420, 431), (1091, 323),
                (421, 813),  (509, 580),  (546, 432),  (328, 665),  (419, 516),
                (325, 616),  (288, 662),  (334, 484),  (409, 245),  (313, 193),
                (215, 203),  (240, 116),  (128, 210),  (232, 75),   (84, 117),
                (72, 76),    (90, 60),    secondaryVariant ? (168, 143) : (92, 56),
            };
            var rects = new RectInt[baseSizes.Length];
            for (int i = 0; i < baseSizes.Length; i++)
            {
                int w = Math.Max(4, baseSizes[i].w / scaleDiv);
                int h = Math.Max(4, baseSizes[i].h / scaleDiv);
                rects[i] = new RectInt(0, 0, w, h);
            }
            return rects;
        }

        [Test]
        public void Pack_PairedPrimaryAndSecondaryNormalAtlases_PreserveNatural4096x4096Layout_And_NeutralDetailSampling()
        {
            RectInt[] mainRects = BuildAsymmetricPairedRigRects(secondaryVariant: false, scaleDiv: 1);
            RectInt[] secRects = BuildAsymmetricPairedRigRects(secondaryVariant: true, scaleDiv: 1);

            const int padding = 4;
            ImagePacker.Pack(mainRects, padding, out RectInt[] mainPacked, out int mainW, out int mainH, requireSquarePOT: false);
            ImagePacker.Pack(secRects, padding, out RectInt[] secPacked, out int secW, out int secH, requireSquarePOT: false);

            // Both primary and secondary must preserve the natural 4096x4096 lazy-tree layout
            // rather than collapsing into a 4096x2048 layout that misaligns secondary normal UVs.
            Assert.That(mainW, Is.EqualTo(4096), $"Expected primary atlas 4096x4096, got {mainW}x{mainH}.");
            Assert.That(mainH, Is.EqualTo(4096), $"Expected primary atlas 4096x4096, got {mainW}x{mainH}.");
            Assert.That(secW, Is.EqualTo(4096), $"Expected secondary atlas 4096x4096, got {secW}x{secH}.");
            Assert.That(secH, Is.EqualTo(4096), $"Expected secondary atlas 4096x4096, got {secW}x{secH}.");

            // All 20 shared body/limb parts must align bit-for-bit between primary and secondary atlases.
            for (int i = 0; i < 20; i++)
            {
                Assert.That(secPacked[i], Is.EqualTo(mainPacked[i]),
                    $"Shared part {i} misaligned between primary ({mainPacked[i]}) and secondary ({secPacked[i]}).");
            }

            // Primary detail sprites (indices 20 and 21) must not intersect any occupied rect in the
            // secondary normal atlas so they cleanly sample neutral transparent normals.
            for (int detailIdx = 20; detailIdx <= 21; detailIdx++)
            {
                RectInt d = mainPacked[detailIdx];
                for (int j = 0; j < secPacked.Length; j++)
                {
                    RectInt s = secPacked[j];
                    bool overlaps = d.xMin < s.xMax && d.xMax > s.xMin && d.yMin < s.yMax && d.yMax > s.yMin;
                    Assert.IsFalse(overlaps,
                        $"Primary detail rect {detailIdx} ({d}) overlaps secondary rect {j} ({s}), causing normal-map bleed.");
                }
            }

            // Non-square POT control: a tall-limb rig whose natural layout fits 1024x512 must not bloat to 1024x1024.
            var tallLimbControl = new[]
            {
                new RectInt(0, 0, 148, 380), new RectInt(0, 0, 138, 377), new RectInt(0, 0, 153, 298),
                new RectInt(0, 0, 105, 287), new RectInt(0, 0, 94, 312),  new RectInt(0, 0, 143, 171),
                new RectInt(0, 0, 210, 104), new RectInt(0, 0, 144, 77),
            };
            ImagePacker.Pack(tallLimbControl, padding, out _, out int ctrlW, out int ctrlH, requireSquarePOT: false);
            Assert.That(ctrlW, Is.EqualTo(1024), $"Tall-limb control width expected 1024, got {ctrlW}x{ctrlH}.");
            Assert.That(ctrlH, Is.EqualTo(512), $"Tall-limb control height expected 512, got {ctrlW}x{ctrlH}.");
        }

        [Test]
        public void Pack_SecondaryNormalAtlas_HeadlessGpuPixelReadback_MatchesReferenceWithinGlobalAndTile32Bounds()
        {
            // End-to-end GPU pixel-readback regression test for paired primary + secondary normal atlas packing.
            // Packs 1/8-scaled primary and secondary NativeArray<Color32> buffers, uploads the secondary normal
            // atlas to a real GPU Texture2D, blits both a shared body sprite UV (positive control) and a detail
            // sprite UV (neutral normal check) into 256x256 RenderTextures, and validates global MAE and
            // 32x32 tile max diff via Texture2D.ReadPixels.
            RectInt[] mainRects = BuildAsymmetricPairedRigRects(secondaryVariant: false, scaleDiv: 8);
            RectInt[] secRects = BuildAsymmetricPairedRigRects(secondaryVariant: true, scaleDiv: 8);
            int count = mainRects.Length;
            const int padding = 1;

            var mainBuffers = new NativeArray<Color32>[count];
            var secBuffers = new NativeArray<Color32>[count];
            var mainWidths = new int[count];
            var mainHeights = new int[count];
            var secWidths = new int[count];
            var secHeights = new int[count];
            var packedMain = default(NativeArray<Color32>);
            var packedSec = default(NativeArray<Color32>);

            Texture2D secondaryTex = null;
            RenderTexture detailRt = null;
            RenderTexture bodyRt = null;
            Texture2D detailReadback = null;
            Texture2D bodyReadback = null;
            RenderTexture prevActive = RenderTexture.active;

            var occupiedNormalColor = new Color32(160, 165, 251, 255);
            var neutralNormalColor = new Color32(0, 0, 0, 0);

            try
            {
                for (int i = 0; i < count; i++)
                {
                    mainWidths[i] = mainRects[i].width;
                    mainHeights[i] = mainRects[i].height;
                    mainBuffers[i] = new NativeArray<Color32>(mainWidths[i] * mainHeights[i], Allocator.TempJob, NativeArrayOptions.ClearMemory);
                    var mainCol = new Color32(255, 240, 24, 255);
                    for (int p = 0; p < mainBuffers[i].Length; p++)
                        mainBuffers[i][p] = mainCol;

                    secWidths[i] = secRects[i].width;
                    secHeights[i] = secRects[i].height;
                    secBuffers[i] = new NativeArray<Color32>(secWidths[i] * secHeights[i], Allocator.TempJob, NativeArrayOptions.ClearMemory);
                    for (int p = 0; p < secBuffers[i].Length; p++)
                        secBuffers[i][p] = occupiedNormalColor;
                }

                ImagePacker.Pack(
                    mainBuffers, mainWidths, mainHeights, padding, 0,
                    out packedMain, out int mainW, out int mainH, out RectInt[] outMainRects, out _, requireSquarePOT: false);
                ImagePacker.Pack(
                    secBuffers, secWidths, secHeights, padding, 0,
                    out packedSec, out int secW, out int secH, out RectInt[] outSecRects, out _, requireSquarePOT: false);

                Assert.That(mainW, Is.EqualTo(512), $"Expected 512x512 scaled primary atlas, got {mainW}x{mainH}.");
                Assert.That(mainH, Is.EqualTo(512), $"Expected 512x512 scaled primary atlas, got {mainW}x{mainH}.");
                Assert.That(secW, Is.EqualTo(512), $"Expected 512x512 scaled secondary atlas, got {secW}x{secH}.");
                Assert.That(secH, Is.EqualTo(512), $"Expected 512x512 scaled secondary atlas, got {secW}x{secH}.");

                // Validate normalized UV sampling directly on the packed CPU buffer (runs in both -nographics and --graphics).
                RectInt detailRect = outMainRects[21];
                RectInt bodyRect = outMainRects[0];
                AssertCpuAtlasUvMetrics(packedSec, secW, secH, detailRect, mainW, mainH, neutralNormalColor, "CPU detail normal UV");
                AssertCpuAtlasUvMetrics(packedSec, secW, secH, bodyRect, mainW, mainH, occupiedNormalColor, "CPU shared body normal UV");

                // When a real GPU device is active (e.g. `unbound test --graphics --force-vulkan`), perform full GPU
                // RenderTexture blit + ReadPixels verification of both global MAE and 32x32 tile max diff.
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    secondaryTex = new Texture2D(secW, secH, TextureFormat.RGBA32, mipChain: false, linear: true);
                    secondaryTex.filterMode = FilterMode.Point;
                    secondaryTex.wrapMode = TextureWrapMode.Clamp;
                    secondaryTex.SetPixelData(packedSec, 0);
                    secondaryTex.Apply(updateMipmaps: false, makeNoLongerReadable: false);

                    const int rtSize = 256;
                    detailRt = new RenderTexture(rtSize, rtSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                    detailRt.Create();
                    bodyRt = new RenderTexture(rtSize, rtSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                    bodyRt.Create();

                    // Blit secondary normal texture using the primary detail sprite's normalized UVs (inset by 0.5px to avoid border bleed).
                    Vector2 detailScale = new Vector2(Math.Max(1f, detailRect.width - 1f) / mainW, Math.Max(1f, detailRect.height - 1f) / mainH);
                    Vector2 detailOffset = new Vector2((detailRect.x + 0.5f) / mainW, (detailRect.y + 0.5f) / mainH);
                    Graphics.Blit(secondaryTex, detailRt, detailScale, detailOffset);

                    // Positive control: blit secondary normal texture using shared body part 0's normalized UVs.
                    Vector2 bodyScale = new Vector2(Math.Max(1f, bodyRect.width - 2f) / mainW, Math.Max(1f, bodyRect.height - 2f) / mainH);
                    Vector2 bodyOffset = new Vector2((bodyRect.x + 1f) / mainW, (bodyRect.y + 1f) / mainH);
                    Graphics.Blit(secondaryTex, bodyRt, bodyScale, bodyOffset);

                    detailReadback = new Texture2D(rtSize, rtSize, TextureFormat.RGBA32, mipChain: false, linear: true);
                    RenderTexture.active = detailRt;
                    detailReadback.ReadPixels(new Rect(0, 0, rtSize, rtSize), 0, 0, false);
                    detailReadback.Apply(false, false);

                    bodyReadback = new Texture2D(rtSize, rtSize, TextureFormat.RGBA32, mipChain: false, linear: true);
                    RenderTexture.active = bodyRt;
                    bodyReadback.ReadPixels(new Rect(0, 0, rtSize, rtSize), 0, 0, false);
                    bodyReadback.Apply(false, false);

                    // Positive control verifies GPU readback is live and body normal aligns pixel-for-pixel.
                    AssertImageGlobalAndTile32Mae(bodyReadback.GetPixels32(), rtSize, rtSize, occupiedNormalColor, 1.0, 2.0, "GPU shared body normal readback");
                    // Detail normal readback verifies neutral transparent sampling with zero normal bleed.
                    AssertImageGlobalAndTile32Mae(detailReadback.GetPixels32(), rtSize, rtSize, neutralNormalColor, 1.0, 2.0, "GPU detail normal readback");
                }
            }
            finally
            {
                RenderTexture.active = prevActive;
                if (detailReadback != null) UnityEngine.Object.DestroyImmediate(detailReadback);
                if (bodyReadback != null) UnityEngine.Object.DestroyImmediate(bodyReadback);
                if (detailRt != null) { detailRt.Release(); UnityEngine.Object.DestroyImmediate(detailRt); }
                if (bodyRt != null) { bodyRt.Release(); UnityEngine.Object.DestroyImmediate(bodyRt); }
                if (secondaryTex != null) UnityEngine.Object.DestroyImmediate(secondaryTex);
                for (int i = 0; i < count; i++)
                {
                    if (mainBuffers[i].IsCreated) mainBuffers[i].Dispose();
                    if (secBuffers[i].IsCreated) secBuffers[i].Dispose();
                }
                if (packedMain.IsCreated) packedMain.Dispose();
                if (packedSec.IsCreated) packedSec.Dispose();
            }
        }

        private static void AssertCpuAtlasUvMetrics(
            NativeArray<Color32> secAtlas, int secW, int secH,
            RectInt mainRect, int mainW, int mainH,
            Color32 expected, string label)
        {
            const int sampleSize = 64;
            var sampled = new Color32[sampleSize * sampleSize];
            for (int y = 0; y < sampleSize; y++)
            {
                float v = (mainRect.y + 0.5f + (y + 0.5f) / sampleSize * Math.Max(1f, mainRect.height - 1f)) / mainH;
                int sy = Math.Clamp((int)(v * secH), 0, secH - 1);
                for (int x = 0; x < sampleSize; x++)
                {
                    float u = (mainRect.x + 0.5f + (x + 0.5f) / sampleSize * Math.Max(1f, mainRect.width - 1f)) / mainW;
                    int sx = Math.Clamp((int)(u * secW), 0, secW - 1);
                    sampled[y * sampleSize + x] = secAtlas[sy * secW + sx];
                }
            }
            AssertImageGlobalAndTile32Mae(sampled, sampleSize, sampleSize, expected, 0.5, 1.0, label);
        }

        private static void AssertImageGlobalAndTile32Mae(
            Color32[] pixels, int width, int height,
            Color32 expected, double maxGlobalMae, double maxTile32Mae, string label)
        {
            double totalErr = 0.0;
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                totalErr += (Math.Abs(c.r - expected.r) + Math.Abs(c.g - expected.g) + Math.Abs(c.b - expected.b)) / 3.0;
            }
            double globalMae = totalErr / pixels.Length;

            double worstTileMae = 0.0;
            int worstTx = 0, worstTy = 0;
            for (int ty = 0; ty + 32 <= height; ty += 32)
            {
                for (int tx = 0; tx + 32 <= width; tx += 32)
                {
                    double tileErr = 0.0;
                    for (int dy = 0; dy < 32; dy++)
                    {
                        int row = (ty + dy) * width + tx;
                        for (int dx = 0; dx < 32; dx++)
                        {
                            Color32 c = pixels[row + dx];
                            tileErr += (Math.Abs(c.r - expected.r) + Math.Abs(c.g - expected.g) + Math.Abs(c.b - expected.b)) / 3.0;
                        }
                    }
                    double tileMae = tileErr / (32.0 * 32.0);
                    if (tileMae > worstTileMae)
                    {
                        worstTileMae = tileMae;
                        worstTx = tx;
                        worstTy = ty;
                    }
                }
            }

            Assert.That(globalMae, Is.LessThanOrEqualTo(maxGlobalMae),
                $"{label}: global MAE {globalMae:F3} exceeded limit {maxGlobalMae:F3}.");
            Assert.That(worstTileMae, Is.LessThanOrEqualTo(maxTile32Mae),
                $"{label}: max 32x32 tile MAE {worstTileMae:F3} at ({worstTx},{worstTy}) exceeded limit {maxTile32Mae:F3}.");
        }

        private static void AssertNoOverlap(RectInt a, RectInt b)
        {
            bool separated = a.xMax <= b.xMin || b.xMax <= a.xMin || a.yMax <= b.yMin || b.yMax <= a.yMin;
            Assert.IsTrue(separated, $"Rectangles {a} and {b} overlap.");
        }
    }
}
