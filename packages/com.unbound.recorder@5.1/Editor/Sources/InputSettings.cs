// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;

namespace UnityEditor.Recorder
{
    [Serializable]
    public abstract class RecorderInputSettings
    {
        protected internal abstract Type InputType { get; }

        [Obsolete("Please use methods CheckForErrors() and CheckForWarnings()")]
        protected internal virtual bool ValidityCheck(List<string> errors)
        {
            int countBefore = errors != null ? errors.Count : 0;
            CheckForErrors(errors);
            return errors == null || errors.Count == countBefore;
        }

        protected internal virtual void CheckForErrors(List<string> errors)
        {
        }

        protected internal virtual void CheckForWarnings(List<string> warnings)
        {
        }
    }
}
