''' <summary>
''' "Choose people" window for the Reports screen.
''' Pick a department and/or tick specific employees. Nothing ticked = everyone.
''' Built entirely in code (no designer file), so it can be added to the project as is.
''' </summary>
Public Class Form_ReportFilter
    Inherits Form

    Private ReadOnly SQL As New SQLControl

    ' All employees loaded once: Employee_ID, display name, department, status
    Private ReadOnly allPeople As New List(Of String())
    Private ReadOnly checkedIDs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private loading As Boolean = False

    ' Guna controls so the corners can be rounded like the rest of the program
    Private ReadOnly cb_Department As New Guna.UI2.WinForms.Guna2ComboBox
    Private ReadOnly txt_Search As New Guna.UI2.WinForms.Guna2TextBox
    Private ReadOnly chk_Inactive As New CheckBox
    Private ReadOnly list_People As New CheckedListBox
    Private ReadOnly lb_Count As New Label
    Private ReadOnly btn_TickShown As New Guna.UI2.WinForms.Guna2Button
    Private ReadOnly btn_Clear As New Guna.UI2.WinForms.Guna2Button
    Private ReadOnly btn_OK As New Guna.UI2.WinForms.Guna2Button
    Private ReadOnly btn_Cancel As New Guna.UI2.WinForms.Guna2Button

    ''' <summary>Result: Employee_IDs to include. Empty list means everyone.</summary>
    Public SelectedIDs As New List(Of String)
    ''' <summary>Result: department chosen, or "" for all departments.</summary>
    Public SelectedDepartment As String = ""
    ''' <summary>Short text for the Reports button, e.g. "PEOPLE: 2 SELECTED".</summary>
    Public SummaryText As String = "PEOPLE: ALL"

    Private ReadOnly darkBg As Color = Color.FromArgb(32, 37, 44)
    Private ReadOnly panelBg As Color = Color.FromArgb(46, 53, 64)

    Public Sub New(ByVal currentIDs As List(Of String), ByVal currentDepartment As String)
        If currentIDs IsNot Nothing Then
            For Each id As String In currentIDs
                checkedIDs.Add(id)
            Next
        End If
        SelectedDepartment = If(currentDepartment, "")
        BuildLayout()
    End Sub

    Private Sub BuildLayout()
        Me.Text = "Choose people for the report"
        Me.FormBorderStyle = FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.StartPosition = FormStartPosition.CenterParent
        Me.ClientSize = New Size(460, 560)
        Me.BackColor = darkBg
        Me.ForeColor = Color.White
        Me.Font = New Font("Segoe UI", 9.75!)
        Branding.ApplyIcon(Me)

        Dim lb1 As New Label With {.Text = "DEPARTMENT", .Location = New Point(16, 14), .AutoSize = True}
        cb_Department.DropDownStyle = ComboBoxStyle.DropDownList
        cb_Department.Location = New Point(16, 36)
        cb_Department.Size = New Size(428, 36)
        cb_Department.BorderRadius = Branding.CornerRadius
        cb_Department.BackColor = Color.Transparent
        cb_Department.ForeColor = Color.FromArgb(40, 40, 40)

        Dim lb2 As New Label With {.Text = "SEARCH NAME OR ID", .Location = New Point(16, 80), .AutoSize = True}
        txt_Search.Location = New Point(16, 102)
        txt_Search.Size = New Size(428, 34)
        txt_Search.BorderRadius = Branding.CornerRadius
        txt_Search.BackColor = Color.Transparent
        txt_Search.ForeColor = Color.FromArgb(40, 40, 40)
        txt_Search.PlaceholderText = "Type a name or ID"

        chk_Inactive.Text = "Show inactive employees"
        chk_Inactive.Location = New Point(16, 142)
        chk_Inactive.AutoSize = True

        list_People.Location = New Point(16, 168)
        list_People.Size = New Size(428, 288)
        list_People.CheckOnClick = True
        list_People.BackColor = panelBg
        list_People.ForeColor = Color.White
        list_People.BorderStyle = BorderStyle.FixedSingle
        list_People.IntegralHeight = False

        lb_Count.Location = New Point(16, 462)
        lb_Count.Size = New Size(428, 20)
        lb_Count.ForeColor = Color.Silver

        StyleButton(btn_TickShown, "TICK ALL SHOWN", New Point(16, 486), 140)
        StyleButton(btn_Clear, "CLEAR TICKS", New Point(162, 486), 120)
        StyleButton(btn_OK, "APPLY", New Point(254, 522), 92)
        StyleButton(btn_Cancel, "CANCEL", New Point(352, 522), 92)
        ' Cancel: dark red, a little brighter on mouse-over
        btn_Cancel.FillColor = Color.FromArgb(160, 28, 28)
        btn_Cancel.HoverState.FillColor = Color.FromArgb(196, 40, 40)
        btn_Cancel.HoverState.BorderColor = Color.FromArgb(196, 40, 40)
        btn_Cancel.HoverState.ForeColor = Color.White

        Me.Controls.AddRange(New Control() {lb1, cb_Department, lb2, txt_Search, chk_Inactive, list_People,
                                            lb_Count, btn_TickShown, btn_Clear, btn_OK, btn_Cancel})
        Me.AcceptButton = btn_OK
        Me.CancelButton = btn_Cancel

        AddHandler Me.Load, AddressOf Form_Load
        AddHandler cb_Department.SelectedIndexChanged, AddressOf Filter_Changed
        AddHandler txt_Search.TextChanged, AddressOf Filter_Changed
        AddHandler chk_Inactive.CheckedChanged, AddressOf Filter_Changed
        AddHandler list_People.ItemCheck, AddressOf List_ItemCheck
        AddHandler btn_TickShown.Click, AddressOf TickShown_Click
        AddHandler btn_Clear.Click, AddressOf Clear_Click
        AddHandler btn_OK.Click, AddressOf OK_Click
        AddHandler btn_Cancel.Click, Sub() Me.DialogResult = DialogResult.Cancel
    End Sub

    Private Sub StyleButton(ByVal b As Guna.UI2.WinForms.Guna2Button, ByVal text As String, ByVal loc As Point, ByVal width As Integer)
        b.Text = text
        b.Location = loc
        b.Size = New Size(width, 30)
        b.BorderRadius = Branding.CornerRadius
        ' Same look as the PAYROLL / ATTENDANCE REPORT buttons: navy, gold text on mouse-over
        b.BorderThickness = 0
        b.FillColor = Branding.Navy
        b.BackColor = Color.Transparent
        b.ForeColor = Color.White
        b.HoverState.FillColor = Branding.NavyHover
        b.HoverState.BorderColor = Branding.NavyHover
        b.HoverState.ForeColor = Branding.Gold
        b.Font = New Font("Segoe UI", 9.0!)
        b.Cursor = Cursors.Hand
    End Sub

    Private Sub Form_Load(ByVal sender As Object, ByVal e As EventArgs)
        SQL.ExecQuery("RETRIEVE_EMPLOYEEINFO")
        If SQL.HasException(True) Then Exit Sub

        Dim departments As New SortedSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each r As DataRow In SQL.DBDT.Rows
            Dim id As String = r("Employee_ID").ToString.Trim
            Dim name As String = r("FullName").ToString.Trim   ' NULL when a middle name is missing
            If name = "" Then name = id
            Dim dept As String = r("Department").ToString.Trim
            Dim status As String = r("Employee_Status").ToString.Trim
            allPeople.Add(New String() {id, name, dept, status})
            If dept <> "" Then departments.Add(dept)
        Next
        allPeople.Sort(Function(a, b) String.Compare(a(1), b(1), StringComparison.OrdinalIgnoreCase))

        loading = True
        cb_Department.Items.Add("ALL DEPARTMENTS")
        For Each d As String In departments
            cb_Department.Items.Add(d)
        Next
        Dim idx As Integer = cb_Department.Items.IndexOf(SelectedDepartment)
        cb_Department.SelectedIndex = If(idx > 0, idx, 0)
        loading = False
        RefreshList()
    End Sub

    Private Function CurrentDepartment() As String
        If cb_Department.SelectedIndex <= 0 Then Return ""
        Return cb_Department.SelectedItem.ToString
    End Function

    Private Sub Filter_Changed(ByVal sender As Object, ByVal e As EventArgs)
        If Not loading Then RefreshList()
    End Sub

    Private Sub RefreshList()
        loading = True
        list_People.BeginUpdate()
        list_People.Items.Clear()
        Dim dept As String = CurrentDepartment()
        Dim q As String = txt_Search.Text.Trim.ToUpper
        For Each p As String() In allPeople
            If dept <> "" AndAlso Not p(2).Equals(dept, StringComparison.OrdinalIgnoreCase) Then Continue For
            If Not chk_Inactive.Checked AndAlso Not p(3).Equals("ACTIVE", StringComparison.OrdinalIgnoreCase) _
               AndAlso Not checkedIDs.Contains(p(0)) Then Continue For
            If q <> "" AndAlso Not (p(1).ToUpper.Contains(q) OrElse p(0).ToUpper.Contains(q)) Then Continue For
            Dim i As Integer = list_People.Items.Add(New PersonItem(p))
            If checkedIDs.Contains(p(0)) Then list_People.SetItemChecked(i, True)
        Next
        list_People.EndUpdate()
        loading = False
        UpdateCount()
    End Sub

    Private Sub List_ItemCheck(ByVal sender As Object, ByVal e As ItemCheckEventArgs)
        If loading Then Exit Sub
        Dim item As PersonItem = CType(list_People.Items(e.Index), PersonItem)
        If e.NewValue = CheckState.Checked Then checkedIDs.Add(item.ID) Else checkedIDs.Remove(item.ID)
        Me.BeginInvoke(New MethodInvoker(AddressOf UpdateCount))
    End Sub

    Private Sub UpdateCount()
        Dim dept As String = CurrentDepartment()
        If checkedIDs.Count = 0 Then
            lb_Count.Text = If(dept = "", "Nothing ticked: the report shows everyone.",
                               "Nothing ticked: the report shows everyone in " & dept & ".")
        Else
            lb_Count.Text = checkedIDs.Count & " ticked: the report shows only them."
        End If
    End Sub

    Private Sub TickShown_Click(ByVal sender As Object, ByVal e As EventArgs)
        For i As Integer = 0 To list_People.Items.Count - 1
            list_People.SetItemChecked(i, True)
        Next
    End Sub

    Private Sub Clear_Click(ByVal sender As Object, ByVal e As EventArgs)
        checkedIDs.Clear()
        RefreshList()
    End Sub

    Private Sub OK_Click(ByVal sender As Object, ByVal e As EventArgs)
        SelectedIDs = New List(Of String)(checkedIDs)
        SelectedDepartment = CurrentDepartment()
        If SelectedIDs.Count > 0 Then
            SummaryText = "PEOPLE: " & SelectedIDs.Count & " SELECTED"
        ElseIf SelectedDepartment <> "" Then
            SummaryText = "PEOPLE: " & SelectedDepartment
        Else
            SummaryText = "PEOPLE: ALL"
        End If
        Me.DialogResult = DialogResult.OK
    End Sub

    Private Class PersonItem
        Public ID As String
        Private ReadOnly caption As String
        Public Sub New(ByVal p As String())
            ID = p(0)
            caption = p(1) & "   (" & p(0) & ")" & If(p(2) <> "", "   " & p(2), "") &
                    If(p(3).Equals("ACTIVE", StringComparison.OrdinalIgnoreCase), "", "   [" & p(3) & "]")
        End Sub
        Public Overrides Function ToString() As String
            Return caption
        End Function
    End Class

End Class
