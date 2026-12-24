using System;
using System.Collections;
using System.IO;
using System.IO.Compression;
using NUnit.Framework;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    public partial class UniversalGpuParityTests
    {
        const int RampWidth = 1024;
        const int RampHeight = 128;

        // Reference format and capture procedure are in the package test notes.
        static Color[] LoadTransfer(string transfer, bool gamma, bool bands)
        {
            var reference = Resources.Load<TextAsset>((gamma ? "Gamma" : "Linear") + transfer);
            Assert.IsNotNull(reference, transfer);
            var data = new Color[RampWidth * (bands ? 4 : RampHeight)];
            using var bytes = new MemoryStream(reference.bytes);
            using var stream = new GZipStream(bytes, CompressionMode.Decompress);
            using var reader = new BinaryReader(stream);
            for (int i = 0; i < data.Length; ++i)
                data[i] = new Color(Mathf.HalfToFloat(reader.ReadUInt16()),
                    Mathf.HalfToFloat(reader.ReadUInt16()), Mathf.HalfToFloat(reader.ReadUInt16()));
            Assert.AreEqual(-1, stream.ReadByte());
            return data;
        }

        static Color TransferInput(int index, bool halo)
        {
            int x = index % RampWidth;
            int y = index / RampWidth;
            if (halo)
            {
                x -= RampWidth / 2;
                y -= RampHeight / 2;
                return x*x + y*y < 64 || (x == 100 && y == 0)
                    ? new Color(8, 4, 2) : new Color(.02f, .01f, .005f);
            }
            float value = x < 512 ? x / 512f : 1 + (x - 512) * 15 / 511f;
            switch (y / 32)
            {
                case 0: return new Color(value, value, value);
                case 1: return new Color(value, value * .25f, value * .03f);
                case 2: return new Color(value * .1f, value, value * .15f);
                default: return new Color(value * .01f, value * .2f, value);
            }
        }

        [UnityTest] public IEnumerator NeutralFloatingPointShoulder() => Transfer("Neutral", .16f, .55f);
        [UnityTest] public IEnumerator AcesPrimaryAndGrayRamps() => Transfer("ACES", .15f, 2);
        [UnityTest] public IEnumerator AcesContrastAndSaturation() => Transfer("contrast", .25f, 3);
        [UnityTest] public IEnumerator BloomPointAndDisk() => Transfer("bloom", .13f, 2.6f);
        [UnityTest] public IEnumerator BicubicBloomPointAndDisk() => Transfer("hq", .16f, 4);
        [UnityTest] public IEnumerator NegativeLensDistortion() => Transfer("lens", 1.1f, 6.2f);

        IEnumerator Transfer(string transfer, float meanLimit, float peakLimit)
        {
            bool halo = transfer == "bloom" || transfer == "hq";
            bool bands = !halo && transfer != "lens";
            bool gamma = QualitySettings.activeColorSpace == ColorSpace.Gamma;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()),64,out var asset);
            cam.targetTexture = Target(RampWidth, RampHeight, 24);
            cam.orthographic = true;
            cam.orthographicSize = 1;
            cam.aspect = 8;
            cam.allowMSAA = false;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            asset.colorGradingMode = ColorGradingMode.HighDynamicRange;
            asset.colorGradingLutSize = 32;
            var mat = Mat("Universal Render Pipeline/Unlit");
            Quad(mat,5).transform.localScale = new Vector3(16,2,1);
            var tex = Own(new Texture2D(RampWidth,RampHeight,TextureFormat.RGBAHalf,false,true));
            tex.filterMode = FilterMode.Point;
            var colors = new Color[RampWidth*RampHeight];
            for (int i = 0; i < colors.Length; ++i) colors[i] = TransferInput(i,halo);
            tex.SetPixels(colors);
            tex.Apply();
            mat.SetTexture("_BaseMap",tex);
            mat.SetColor("_BaseColor",Color.white);
            var volume = Own(new GameObject("Grading")).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100;
            var profile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            volume.sharedProfile = profile;
            var tone = profile.Add<Tonemapping>(true);
            var bloom = profile.Add<Bloom>(true);
            var lens = profile.Add<LensDistortion>(true);
            var adjustment = profile.Add<ColorAdjustments>(true);
            if (halo)
            {
                bloom.threshold.Override(.9f);
                bloom.intensity.Override(1);
                bloom.scatter.Override(.8f);
                bloom.highQualityFiltering.Override(transfer == "hq");
            }
            else if (bands)
            {
                tone.mode.Override(transfer == "Neutral" ? TonemappingMode.Neutral : TonemappingMode.ACES);
                if (transfer == "contrast")
                {
                    adjustment.contrast.Override(25);
                    adjustment.saturation.Override(15);
                }
            }
            else lens.intensity.Override(-.2f);
            yield return null;
            cam.Render();
            yield return null;
            var image = Read(cam.targetTexture);
            var expected = LoadTransfer(transfer,gamma,bands);
            Check(transfer,RampWidth,RampHeight,i => Rgb(image[i],
                expected[bands ? (i/RampWidth/32)*RampWidth + i%RampWidth : i]),meanLimit,peakLimit);
        }

        [UnityTest]
        public IEnumerator LdrLinearStripAndWhiteEndpoint()
        {
            var lut = Bake(false,1);
            yield return null;
            var strip = Read(lut);
            float Sample(int index)
            {
                float linear = Mathf.Min(index / 31f, 127f / 128f);
                return Mathf.Round(Mathf.HalfToFloat(Mathf.FloatToHalf(linear)) * 255) / 255f;
            }
            Check("LDR linear strip",1024,32,i => Rgb(strip[i],
                new Color(Sample(i%32),Sample(i/1024),Sample((i/32)%32))),.03f,.1f);
        }
    }
}
