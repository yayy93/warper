using UnityEditor;
using UnityEngine;

namespace Warper.EditorTools
{
    public static class ShaderCheck
    {
        [MenuItem("Warper/Check Shaders")]
        public static void Check()
        {
            foreach (var n in new[] { "Warper/Lit", "Warper/Holo", "Warper/Water", "Warper/Fade" })
            {
                var s = Shader.Find(n);
                if (s == null) { Debug.LogError("WARPER-SHADER missing " + n); continue; }
                ShaderUtil.CompilePass(new Material(s), 0, true);
                var msgs = ShaderUtil.GetShaderMessages(s);
                Debug.Log($"WARPER-SHADER {n}: hasError={ShaderUtil.ShaderHasError(s)} supported={s.isSupported} passes={s.passCount} messages={msgs.Length}");
                foreach (var m in msgs) Debug.Log($"WARPER-SHADER   {m.severity} {m.message} line {m.line} {m.platform}");
            }
        }

        public static void CheckBatch() { Check(); EditorApplication.Exit(0); }
    }
}
