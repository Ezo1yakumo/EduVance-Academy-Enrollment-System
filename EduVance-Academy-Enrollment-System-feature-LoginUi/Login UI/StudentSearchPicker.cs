using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Login_UI
{
    // Replaces the visible ComboBox with a search TextBox, while retaining
    // the original (data-bound) ComboBox for all existing selection events.
    public sealed class StudentSearchPicker : UserControl
    {
        private sealed class StudentChoice
        {
            public int StudentId;
            public string FullName;
            public string Grade;
            public string Section;

            public override string ToString()
            {
                string result = FullName + "  |  ID: " + StudentId;
                if (!String.IsNullOrWhiteSpace(Grade)) result += "  |  " + Grade;
                if (!String.IsNullOrWhiteSpace(Section)) result += " / " + Section;
                return result;
            }
        }

        private readonly ComboBox source;
        private readonly TextBox searchBox;
        private readonly ListBox suggestions;
        private readonly List<StudentChoice> choices = new List<StudentChoice>();
        private Form owningForm;
        private bool synchronizing;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string text);

        private StudentSearchPicker(ComboBox original)
        {
            source = original;
            searchBox = new TextBox
            {
                Name = "txtSearchEnrolledStudent",
                Dock = DockStyle.Fill,
                Font = source.Font,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(searchBox);

            searchBox.HandleCreated += (s, e) =>
                SendMessage(searchBox.Handle, 0x1501, (IntPtr)1,
                    "Search by student name or ID...");

            suggestions = new ListBox
            {
                Name = "lstStudentSearchResults",
                Font = new Font("Segoe UI", 9.5f),
                BorderStyle = BorderStyle.FixedSingle,
                IntegralHeight = false,
                Visible = false,
                TabStop = true
            };

            searchBox.TextChanged += SearchChanged;
            searchBox.KeyDown += SearchKeyDown;
            searchBox.Click += (s, e) => ShowMatches();
            suggestions.MouseDown += (s, e) =>
            {
                int idx = suggestions.IndexFromPoint(e.Location);
                if (idx >= 0)
                {
                    suggestions.SelectedIndex = idx;
                    SelectCurrent();
                }
            };
            suggestions.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    SelectCurrent();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    suggestions.Hide();
                    searchBox.Focus();
                }
            };
            source.DataSourceChanged += (s, e) =>
            {
                RebuildChoices();
                SyncSelected();
            };
            source.SelectedIndexChanged += (s, e) => SyncSelected();
            source.EnabledChanged += (s, e) =>
            {
                searchBox.Enabled = source.Enabled;
                if (!source.Enabled) suggestions.Hide();
            };
            searchBox.Enabled = source.Enabled;
            SizeChanged += (s, e) => { if (suggestions.Visible) PositionSuggestions(); };
            VisibleChanged += (s, e) => { if (!Visible) suggestions.Hide(); };
            Disposed += (s, e) =>
            {
                if (owningForm != null)
                    owningForm.Deactivate -= Form_Deactivate;
                if (!suggestions.IsDisposed) suggestions.Dispose();
            };

            RebuildChoices();
            SyncSelected();
        }

        public static void Attach(ComboBox combo)
        {
            if (combo == null || combo.Parent == null)
                throw new ArgumentException("The student ComboBox must already be in a layout.");

            TableLayoutPanel table = combo.Parent as TableLayoutPanel;
            if (table == null)
                throw new InvalidOperationException(
                    "StudentSearchPicker requires the student ComboBox to be inside a TableLayoutPanel.");

            TableLayoutPanelCellPosition location = table.GetPositionFromControl(combo);
            int columnSpan = table.GetColumnSpan(combo);
            int rowSpan = table.GetRowSpan(combo);
            Padding margin = combo.Margin;
            int tabIndex = combo.TabIndex;

            table.Controls.Remove(combo);
            StudentSearchPicker picker = new StudentSearchPicker(combo)
            {
                Name = "studentSearchPicker",
                Dock = DockStyle.Fill,
                Margin = margin,
                TabIndex = tabIndex
            };
            table.Controls.Add(picker, location.Column, location.Row);
            table.SetColumnSpan(picker, columnSpan);
            table.SetRowSpan(picker, rowSpan);

            // The existing code still reads cmbStudent.SelectedValue and
            // listens to cmbStudent.SelectedIndexChanged.
            picker.Controls.Add(combo);
            combo.Dock = DockStyle.None;
            combo.SetBounds(0, 0, 1, 1);
            combo.Visible = false;
            picker.EnsureOverlay();
        }

        private void EnsureOverlay()
        {
            Form form = FindForm();
            if (form == null) return;
            if (!Object.ReferenceEquals(owningForm, form))
            {
                if (owningForm != null)
                    owningForm.Deactivate -= Form_Deactivate;
                owningForm = form;
                owningForm.Deactivate += Form_Deactivate;
            }
            if (!Object.ReferenceEquals(suggestions.Parent, form))
            {
                if (suggestions.Parent != null)
                    suggestions.Parent.Controls.Remove(suggestions);
                form.Controls.Add(suggestions);
            }
        }

        private void Form_Deactivate(object sender, EventArgs e) { suggestions.Hide(); }

        private void PositionSuggestions()
        {
            if (owningForm == null || owningForm.IsDisposed) return;
            Point screen = searchBox.PointToScreen(new Point(0, searchBox.Height));
            Point origin = owningForm.PointToClient(screen);
            int width = Math.Max(260, searchBox.Width);
            // Match the actual ListBox row height so exactly five rows fit.
            int visibleRows = Math.Min(5, suggestions.Items.Count);
            int height = visibleRows * suggestions.ItemHeight + 4;
            if (origin.Y + height > owningForm.ClientSize.Height)
            {
                Point above = searchBox.PointToScreen(Point.Empty);
                origin = owningForm.PointToClient(above);
                origin.Y -= height;
            }
            int x = Math.Max(0, Math.Min(origin.X, Math.Max(0, owningForm.ClientSize.Width - width)));
            int y = Math.Max(0, origin.Y);
            suggestions.SetBounds(x, y, width, Math.Max(33, height));
            suggestions.BringToFront();
        }

        private void RebuildChoices()
        {
            choices.Clear();
            HashSet<int> seen = new HashSet<int>();
            object data = source.DataSource;
            BindingSource binding = data as BindingSource;
            if (binding != null) data = binding.List;

            DataTable table = data as DataTable;
            if (table != null)
            {
                foreach (DataRow row in table.Rows) TryAdd(row, seen);
            }
            else
            {
                DataView view = data as DataView;
                if (view != null)
                {
                    foreach (DataRowView row in view) TryAdd(row.Row, seen);
                }
                else
                {
                    foreach (object item in source.Items)
                    {
                        DataRowView rv = item as DataRowView;
                        if (rv != null) TryAdd(rv.Row, seen);
                        else
                        {
                            DataRow r = item as DataRow;
                            if (r != null) TryAdd(r, seen);
                            else TryAddObject(item, seen);
                        }
                    }
                }
            }
        }

        private void TryAdd(DataRow row, HashSet<int> seen)
        {
            if (!row.Table.Columns.Contains("StudentID") ||
                !row.Table.Columns.Contains("FullName")) return;
            int id;
            if (!Int32.TryParse(Convert.ToString(row["StudentID"]), out id) || !seen.Add(id)) return;
            choices.Add(new StudentChoice
            {
                StudentId = id,
                FullName = Convert.ToString(row["FullName"]) ?? "",
                Grade = row.Table.Columns.Contains("GradeLevel")
                    ? Convert.ToString(row["GradeLevel"]) : "",
                Section = row.Table.Columns.Contains("SectionName")
                    ? Convert.ToString(row["SectionName"]) : ""
            });
        }

        private void TryAddObject(object item, HashSet<int> seen)
        {
            if (item == null) return;
            PropertyDescriptorCollection properties = TypeDescriptor.GetProperties(item);
            PropertyDescriptor idProp = properties.Find("StudentID", true);
            PropertyDescriptor nameProp = properties.Find("FullName", true);
            if (idProp == null || nameProp == null) return;
            int id;
            if (!Int32.TryParse(Convert.ToString(idProp.GetValue(item)), out id) || !seen.Add(id)) return;
            PropertyDescriptor grade = properties.Find("GradeLevel", true);
            PropertyDescriptor section = properties.Find("SectionName", true);
            choices.Add(new StudentChoice
            {
                StudentId = id,
                FullName = Convert.ToString(nameProp.GetValue(item)) ?? "",
                Grade = grade == null ? "" : Convert.ToString(grade.GetValue(item)),
                Section = section == null ? "" : Convert.ToString(section.GetValue(item))
            });
        }

        private void SyncSelected()
        {
            if (synchronizing) return;
            synchronizing = true;
            try
            {
                int id;
                if (source.SelectedIndex >= 0 &&
                    Int32.TryParse(Convert.ToString(source.SelectedValue), out id))
                {
                    StudentChoice found = choices.FirstOrDefault(c => c.StudentId == id);
                    searchBox.Text = found == null ? "" : found.FullName + " (ID: " + found.StudentId + ")";
                }
                else
                    searchBox.Clear();
                searchBox.SelectionStart = searchBox.Text.Length;
                suggestions.Hide();
            }
            finally { synchronizing = false; }
        }

        private void SearchChanged(object sender, EventArgs e)
        {
            if (synchronizing) return;
            synchronizing = true;
            try { source.SelectedIndex = -1; }
            finally { synchronizing = false; }
            ShowMatches();
        }

        private void ShowMatches()
        {
            EnsureOverlay();
            if (owningForm == null) return;
            // Refresh on every search, so results also work after late SQL binding.
            RebuildChoices();
            string term = searchBox.Text.Trim();
            if (term.Length == 0 || !searchBox.Enabled || !Visible)
            {
                suggestions.Hide();
                return;
            }

            List<StudentChoice> matching = choices.Where(c =>
                c.StudentId.ToString().Contains(term) ||
                c.FullName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
            ).Take(40).ToList();

            suggestions.BeginUpdate();
            suggestions.Items.Clear();
            foreach (StudentChoice item in matching) suggestions.Items.Add(item);
            suggestions.EndUpdate();
            if (matching.Count == 0)
            {
                suggestions.Hide();
                return;
            }
            PositionSuggestions();
            suggestions.Visible = true;
            suggestions.BringToFront();
        }

        private void SearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                suggestions.Hide();
                e.Handled = true;
                return;
            }
            if (!suggestions.Visible || suggestions.Items.Count == 0) return;
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up)
            {
                int selected = suggestions.SelectedIndex;
                if (e.KeyCode == Keys.Down)
                    suggestions.SelectedIndex = Math.Min(suggestions.Items.Count - 1, selected + 1);
                else
                    suggestions.SelectedIndex = Math.Max(0, selected - 1);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                if (suggestions.SelectedIndex < 0) suggestions.SelectedIndex = 0;
                SelectCurrent();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void SelectCurrent()
        {
            StudentChoice choice = suggestions.SelectedItem as StudentChoice;
            if (choice == null) return;
            synchronizing = true;
            try
            {
                source.SelectedValue = choice.StudentId;
                searchBox.Text = choice.FullName + " (ID: " + choice.StudentId + ")";
                searchBox.SelectionStart = searchBox.Text.Length;
            }
            finally { synchronizing = false; }
            suggestions.Hide();
            searchBox.Focus();
        }
    }
}
