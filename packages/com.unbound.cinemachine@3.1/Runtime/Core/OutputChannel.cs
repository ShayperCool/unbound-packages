// Clean-room Unbound Cinemachine implementation.
#pragma warning disable 0108, 0109, 0114, 0649, 0067
namespace Unity.Cinemachine
{
    [System.Flags]
    public enum OutputChannels
    {
        Default = 1,
        Channel01 = 2,
        Channel02 = 4,
        Channel03 = 8,
        Channel04 = 16,
        Channel05 = 32,
        Channel06 = 64,
        Channel07 = 128,
        Channel08 = 256,
        Channel09 = 512,
        Channel10 = 1024,
        Channel11 = 2048,
        Channel12 = 4096,
        Channel13 = 8192,
        Channel14 = 16384,
        Channel15 = 32768,
    }
}
