using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class ShortcutSetupForm
    {
        public bool PreFilterMessage(ref Message message)
        {
            if (!recording || !ContainsFocus || ActiveForm != this)
            {
                return false;
            }

            if (message.Msg == 0x0100 || message.Msg == 0x0104)
            {
                Keys key = (Keys)(message.WParam.ToInt32() & (int)Keys.KeyCode);
                uint modifiers = ReadModifiers();
                if (key == Keys.Escape && modifiers == 0)
                {
                    StopRecording();
                    return true;
                }

                if (key == Keys.Tab && (modifiers & ~NativeMethods.ModShift) == 0)
                {
                    StopRecording();
                    SelectNextControl(ActiveControl, modifiers == 0, true, true, true);
                    return true;
                }

                if (GetKeyState((int)Keys.RMenu) < 0
                    && (modifiers & NativeMethods.ModControl) != 0)
                {
                    draftModifiers = 0;
                    draftKey = 0;
                    RefreshCandidate();
                    SetStatus("AltGr is used for typing",
                        "Use left Alt, or choose Ctrl and Alt on the on-screen keyboard.", true, false);
                    return true;
                }

                if ((message.LParam.ToInt64() & (1L << 30)) != 0)
                {
                    return true;
                }

                uint modifier = GetModifier(key);
                if (modifier != 0)
                {
                    draftModifiers = modifiers | modifier;
                    draftKey = 0;
                }
                else
                {
                    draftModifiers = modifiers;
                    draftKey = (uint)key;
                }

                RefreshCandidate();
                return true;
            }

            return message.Msg == 0x0101 || message.Msg == 0x0105
                || message.Msg == 0x0102 || message.Msg == 0x0106
                || message.Msg == 0x0103 || message.Msg == 0x0107
                || message.Msg == 0x0109 || message.Msg == 0x0286;
        }

        public void CaptureRegisteredShortcut(ShortcutDefinition shortcut)
        {
            if (recording && ContainsFocus && ActiveForm == this && shortcut != null)
            {
                SetDraft(shortcut);
            }
        }

        private void StartRecording()
        {
            recording = true;
            recordButton.Text = "Stop recording";
            recordButton.IsActive = true;
            draftModifiers = 0;
            draftKey = 0;
            Application.AddMessageFilter(this);
            RefreshCandidate();
        }

        private void StopRecording()
        {
            if (!recording)
            {
                return;
            }

            recording = false;
            Application.RemoveMessageFilter(this);
            recordButton.Text = "Record keys";
            recordButton.IsActive = false;
            RefreshCandidate();
        }

        private void OnKeyboardKeyChosen(uint virtualKey, uint modifier)
        {
            StopRecording();
            if (modifier != 0)
            {
                draftModifiers ^= modifier;
            }
            else
            {
                draftKey = draftKey == virtualKey ? 0 : virtualKey;
            }

            RefreshCandidate();
        }

        private void SetDraft(ShortcutDefinition shortcut)
        {
            draftModifiers = shortcut.Modifiers & ~NativeMethods.ModNoRepeat;
            draftKey = shortcut.VirtualKey;
            RefreshCandidate();
        }

        private void RefreshCandidate()
        {
            keyboard.SetChord(draftModifiers, draftKey);
            chordReadout.SetChord(draftModifiers, draftKey, recording);

            string error;
            bool valid = ShortcutDefinition.TryCreate(draftModifiers, draftKey, out candidate, out error);
            checkButton.Enabled = valid && checkShortcut != null;
            saveButton.Enabled = valid;
            if (draftKey == 0)
            {
                saveButton.Enabled = false;
                SetStatus(recording ? "Listening in this window" : "Choose a combination",
                    recording
                        ? "Hold Ctrl, Alt, or Win and press one key. Escape or Tab stops recording."
                        : "No key is selected yet.",
                    false, false);
                return;
            }

            if (!valid)
            {
                SetStatus("Choose another combination", error, true, false);
                return;
            }

            if (checkShortcut == null)
            {
                SetStatus("Ready to check", "Save shortcut to check whether Windows can use it.", false, false);
                return;
            }

            error = checkShortcut(candidate);
            if (!string.IsNullOrEmpty(error))
            {
                saveButton.Enabled = false;
                SetStatus("Shortcut is not available", error + " Choose another combination, or check again.", true, false);
                return;
            }

            SetStatus("Available on this PC", string.Empty, false, true);
        }

        private void SetStatus(string title, string detail, bool isError, bool isAvailable)
        {
            lastStatusTitle = title;
            lastStatusDetail = detail;
            lastStatusIsError = isError;
            lastStatusIsAvailable = isAvailable;

            Color bg = isError ? DarkHudTheme.StatusErrorBg
                : isAvailable ? DarkHudTheme.StatusOkBg
                : DarkHudTheme.StatusInfoBg;
            Color border = isError ? DarkHudTheme.StatusErrorBorder
                : isAvailable ? DarkHudTheme.StatusOkBorder
                : DarkHudTheme.StatusInfoBorder;
            Color textColor = isError ? DarkHudTheme.StatusErrorText
                : isAvailable ? DarkHudTheme.StatusOkText
                : DarkHudTheme.StatusInfoText;

            bool hasDetail = !string.IsNullOrEmpty(detail);

            statusPanel.SuspendLayout();
            statusLayout.SuspendLayout();
            statusPanel.CardFillColor = bg;
            statusPanel.CardBorderColor = border;
            statusLayout.BackColor = bg;
            statusLabel.BackColor = bg;
            statusLabel.ForeColor = textColor;
            statusLabel.Margin = hasDetail ? new Padding(0, 0, 0, 2) : Padding.Empty;
            statusLayout.SetRowSpan(statusLabel, hasDetail ? 1 : 2);
            statusDetail.BackColor = bg;
            statusDetail.ForeColor = textColor;
            statusDetail.Text = detail;
            statusDetail.Visible = hasDetail;
            checkButton.Visible = isError && checkShortcut != null;
            statusLabel.SetStatus(title, detail);
            statusLayout.ResumeLayout(true);
            statusPanel.ResumeLayout(true);
            statusPanel.Invalidate();
        }

        private void OnSaveClick(object sender, EventArgs eventArgs)
        {
            StopRecording();
            RefreshCandidate();
            if (candidate == null || !saveButton.Enabled)
            {
                return;
            }

            string error = applyShortcut(candidate);
            if (!string.IsNullOrEmpty(error))
            {
                SetStatus("Shortcut was not saved", error, true, false);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private static uint GetModifier(Keys key)
        {
            switch (key)
            {
                case Keys.ControlKey:
                case Keys.LControlKey:
                case Keys.RControlKey: return NativeMethods.ModControl;
                case Keys.Menu:
                case Keys.LMenu:
                case Keys.RMenu: return NativeMethods.ModAlt;
                case Keys.ShiftKey:
                case Keys.LShiftKey:
                case Keys.RShiftKey: return NativeMethods.ModShift;
                case Keys.LWin:
                case Keys.RWin: return NativeMethods.ModWin;
                default: return 0;
            }
        }

        private static uint ReadModifiers()
        {
            uint modifiers = 0;
            if (GetKeyState((int)Keys.ControlKey) < 0) modifiers |= NativeMethods.ModControl;
            if (GetKeyState((int)Keys.Menu) < 0) modifiers |= NativeMethods.ModAlt;
            if (GetKeyState((int)Keys.ShiftKey) < 0) modifiers |= NativeMethods.ModShift;
            if (GetKeyState((int)Keys.LWin) < 0 || GetKeyState((int)Keys.RWin) < 0) modifiers |= NativeMethods.ModWin;
            return modifiers;
        }

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int virtualKey);
    }
}
