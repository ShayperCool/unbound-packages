using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    [InverseRigConstraint(typeof(MultiParentConstraint))]
    public class MultiParentInverseConstraint : OverrideRigConstraint<MultiParentConstraint, MultiParentInverseConstraintJob, MultiParentConstraintData, MultiParentInverseConstraintJobBinder<MultiParentConstraintData>>
    {
        public MultiParentInverseConstraint(MultiParentConstraint baseConstraint)
            : base(baseConstraint)
        {
        }
    }
}
