// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections;
using UnityEditor;
using UnityEditor.Compilation;

namespace UnityEngine.TestTools
{
    public class EnterPlayMode : IEditModeTestYieldInstruction
    {
        public bool ExpectDomainReload { get; }
        public bool ExpectedPlaymodeState => false;

        public EnterPlayMode(bool expectDomainReload = true)
        {
            ExpectDomainReload = expectDomainReload;
        }

        public IEnumerator Perform()
        {
            if (EditorApplication.isPlaying)
                yield break;

            EditorApplication.EnterPlaymode();
            while (!EditorApplication.isPlaying)
            {
                yield return null;
            }
        }
    }

    public class ExitPlayMode : IEditModeTestYieldInstruction
    {
        public bool ExpectDomainReload => false;
        public bool ExpectedPlaymodeState => false;

        public ExitPlayMode()
        {
        }

        public IEnumerator Perform()
        {
            if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
                yield break;

            EditorApplication.ExitPlaymode();
            while (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                yield return null;
            }
        }
    }

    public class RecompileScripts : IEditModeTestYieldInstruction
    {
        public static RecompileScripts Current { get; private set; }

        public bool ExpectDomainReload => true;
        public bool ExpectedPlaymodeState => false;
        public bool ExpectScriptCompilation { get; }
        public bool ExpectScriptCompilationSuccess { get; }

        public RecompileScripts()
            : this(true, true)
        {
        }

        public RecompileScripts(bool expectScriptCompilation)
            : this(expectScriptCompilation, true)
        {
        }

        public RecompileScripts(bool expectScriptCompilation, bool expectScriptCompilationSuccess)
        {
            ExpectScriptCompilation = expectScriptCompilation;
            ExpectScriptCompilationSuccess = expectScriptCompilationSuccess;
        }

        public IEnumerator Perform()
        {
            Current = this;
            bool compilationFinished = false;
            bool hadErrors = false;

            void OnAssemblyCompilationFinished(string assemblyPath, CompilerMessage[] messages)
            {
                if (messages == null)
                    return;
                for (int i = 0; i < messages.Length; i++)
                {
                    if (messages[i].type == CompilerMessageType.Error)
                        hadErrors = true;
                }
            }

            void OnCompilationFinished(object obj)
            {
                compilationFinished = true;
            }

            CompilationPipeline.assemblyCompilationFinished += OnAssemblyCompilationFinished;
            CompilationPipeline.compilationFinished += OnCompilationFinished;
            try
            {
                CompilationPipeline.RequestScriptCompilation();
                yield return null;

                int guard = 0;
                while ((EditorApplication.isCompiling || (!compilationFinished && ExpectScriptCompilation)) && guard++ < 600)
                {
                    yield return null;
                }

                if (ExpectScriptCompilationSuccess && hadErrors)
                {
                    throw new Exception("Script compilation failed when compilation success was expected.");
                }
                if (!ExpectScriptCompilationSuccess && !hadErrors && compilationFinished)
                {
                    throw new Exception("Script compilation succeeded when compilation failure was expected.");
                }
            }
            finally
            {
                CompilationPipeline.assemblyCompilationFinished -= OnAssemblyCompilationFinished;
                CompilationPipeline.compilationFinished -= OnCompilationFinished;
                Current = null;
            }
        }
    }

    public class WaitForDomainReload : IEditModeTestYieldInstruction
    {
        public bool ExpectDomainReload => true;
        public bool ExpectedPlaymodeState => false;

        public WaitForDomainReload()
        {
        }

        public IEnumerator Perform()
        {
            yield return null;
            int guard = 0;
            while (EditorApplication.isCompiling && guard++ < 600)
            {
                yield return null;
            }
        }
    }
}
