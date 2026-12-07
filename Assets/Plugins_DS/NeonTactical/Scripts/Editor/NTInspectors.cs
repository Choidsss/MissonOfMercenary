using UnityEditor;
using UnityEditor.UI;

namespace NeonTactical.EditorTools
{
    // Unity's Button / Selectable inspectors hide fields added by subclasses; these draw them.

    [CustomEditor(typeof(NTButton), true)]
    [CanEditMultipleObjects]
    public class NTButtonEditor : ButtonEditor
    {
        static readonly string[] Props = { "style", "background", "frame", "label", "subLabel", "caret", "content", "focusShift", "selectOnHover", "description" };

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            serializedObject.Update();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Neon Tactical", EditorStyles.boldLabel);
            foreach (var p in Props)
            {
                var sp = serializedObject.FindProperty(p);
                if (sp != null) EditorGUILayout.PropertyField(sp, true);
            }
            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(NTOption), true)]
    [CanEditMultipleObjects]
    public class NTOptionEditor : SelectableEditor
    {
        static readonly string[] Props =
        {
            "key", "title", "description", "kind", "isOn", "min", "max", "step", "value", "format", "maxLabel",
            "options", "index", "wrap", "rowBackground", "focusBar", "label", "valueText", "switchTrack", "switchKnob",
            "switchKnobImage", "sliderFill", "sliderHandle", "sliderHandleImage", "segmentBackgrounds", "segmentLabels",
            "arrowLeft", "arrowRight", "onValueChanged"
        };

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            serializedObject.Update();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Neon Tactical", EditorStyles.boldLabel);
            foreach (var p in Props)
            {
                var sp = serializedObject.FindProperty(p);
                if (sp != null) EditorGUILayout.PropertyField(sp, true);
            }
            if (serializedObject.ApplyModifiedProperties())
                foreach (var t in targets) ((NTOption)t).Refresh(true);
        }
    }
}
