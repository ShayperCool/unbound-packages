using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Unity.2D.IK.Runtime")]
[assembly: InternalsVisibleTo("Unity.2D.Animation.Editor")]
[assembly: InternalsVisibleTo("Unity.2D.IK.Editor")]
[assembly: InternalsVisibleTo("Unity.2D.Psdimporter.Editor")]
[assembly: InternalsVisibleTo("Unity.2D.Psdimporter.EditorTests")]
[assembly: InternalsVisibleTo("Unity.2D.Aseprite.Editor")]
[assembly: InternalsVisibleTo("Unity.2D.Aseprite.EditorTests")]
[assembly: InternalsVisibleTo("Unity.2D.Animation.EditorTests")]
[assembly: InternalsVisibleTo("Unity.2D.Animation.RuntimeTests")]
[assembly: InternalsVisibleTo("Unity.2D.IK.EditorTests")]
[assembly: InternalsVisibleTo("Unity.2D.IK.RuntimeTests")]
[assembly: InternalsVisibleTo("Unity.RenderPipelines.Universal.2D.Runtime")]
[assembly: InternalsVisibleTo("Unity.RenderPipelines.Universal.2D.Editor")]
[assembly: InternalsVisibleTo("Unity.RenderPipelines.Universal.Runtime")]
[assembly: InternalsVisibleTo("Unity.RenderPipelines.Universal.Editor")]

#if !HAS_UNITY_2D_COMMON
namespace UnityEngine.U2D.Common
{
    internal interface IPreviewable
    {
        void OnPreviewUpdate();
    }
}
#endif
