using System;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>Yes / no modal. Opened through NTMenuController.Ask(...).</summary>
    [AddComponentMenu("Neon Tactical/NT Confirm Dialog")]
    public class NTConfirmDialog : MonoBehaviour
    {
        public NTMenuController controller;
        public Text title;
        public Text body;
        public Text confirmLabel;
        public NTScreen screen;

        Action onConfirm;

        public void Setup(string t, string b, string confirmText, Action confirmAction)
        {
            if (title) title.text = t;
            if (body) body.text = b;
            if (confirmLabel) confirmLabel.text = confirmText;
            onConfirm = confirmAction;
        }

        public void Confirm()
        {
            var a = onConfirm;
            onConfirm = null;
            if (controller) controller.Back();
            if (a != null) a();
        }

        public void Cancel()
        {
            onConfirm = null;
            if (controller) controller.Back();
        }
    }
}
