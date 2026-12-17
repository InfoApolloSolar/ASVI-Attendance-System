Public Class Form_ManageReport

    Dim SQL As New SQLControl
    Dim Payroll As New Payroll

    ' People filter (empty list + empty department = everyone)
    Dim filterIDs As New List(Of String)
    Dim filterDept As String = ""
    Dim btn_Filter As New Guna.UI2.WinForms.Guna2Button

    Private Sub Form_ManagePayroll_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles MyBase.Load
        dt_CutOffStart.Value = Date.Today
        dt_CutOffEnd.Value = Date.Today
        AddPeopleFilterButton()
        'dt_CutOffEnd.Value = #6/25/2020#
        'dt_CutOffStart.Value =#6/11/2020#
        'GenerateEmployeePayslip(dt_CutOffStart.Value.ToString, dt_CutOffEnd.Value.AddDays(1).ToString)
    End Sub


    Private Sub dt_CutOffStart_ValueChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles dt_CutOffStart.ValueChanged
        txt_CutoffStart.Text = "FROM: " & Format(dt_CutOffStart.Value, "MMM-dd-yyyy").ToUpper
    End Sub

    Private Sub btn_ShowCutOffCalendar_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_ShowCutOffCalendar.Click
        dt_CutOffStart.Focus()
        SendKeys.Send("{F4}")
    End Sub

    Private Sub btn_SholwCalendarTO_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_SholwCalendarTO.Click
        dt_CutOffEnd.Focus()
        SendKeys.Send("{F4}")
    End Sub

    Private Sub dt_CutOffEnd_ValueChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles dt_CutOffEnd.ValueChanged
        txt_CutoffEnd.Text = "TO: " & Format(dt_CutOffEnd.Value, "MMM-dd-yyyy").ToUpper
    End Sub

    Public Sub GenerateEmployeePayslip(ByVal StartDate As String, ByVal EndDate As String)
        SQL.AddParam("@StartDate", StartDate)
        SQL.AddParam("@EndDate", EndDate)

        Dim DT1 As New DataTable
        SQL.ExecQuery("RETRIVE_EMPLOYEE_PAYSLIP_INFORMATION")
        DT1 = ApplyPeopleFilter(SQL.DBDT)

        If SQL.HasException(True) Then Exit Sub

        SQL.AddParam("@StartDate", StartDate)
        SQL.AddParam("@EndDate", EndDate)
        SQL.ExecQuery("RETRIEVE_TOTAL_LIABILITY")

        Dim DT2 As New DataTable
        If SQL.HasException(True) Then Exit Sub
        DT2 = ApplyPeopleFilter(SQL.DBDT)


        Dim PayrollReport As New PayRoll_Report


        'PayrollReport.SetDataSource(SQL.DBDT)
        PayrollReport.Database.Tables("TBL_EMPLOYEE_INFORMATION").SetDataSource(DT1)
        PayrollReport.Database.Tables("TBL_EMPLOYEE_LIABILITY").SetDataSource(DT2)

        PayrollReport.SetParameterValue("MonthlyWorkDays", CountValidMonthlyWorkDays())
        PayrollReport.SetParameterValue("HolidayAdditional", Payroll.HolidayAdditionalBonus(dt_CutOffStart.Value, dt_CutOffEnd.Value.AddDays(1)))
        PayrollReport.SetParameterValue("RegularHoliday", Payroll.TotalHolidayCount(dt_CutOffStart.Value, dt_CutOffEnd.Value.AddDays(1), "REGULAR HOLIDAY"))
        PayrollReport.SetParameterValue("RegularHolidayPay", Payroll.HolidayPaymentByType("REGULAR HOLIDAY"))
        PayrollReport.SetParameterValue("SpecialHoliday", Payroll.TotalHolidayCount(dt_CutOffStart.Value, dt_CutOffEnd.Value.AddDays(1), "SPECIAL HOLIDAY"))
        PayrollReport.SetParameterValue("SpecialHolidayPay", Payroll.HolidayPaymentByType("SPECIAL HOLIDAY"))

        If chk_SSS.Checked = True Then
            PayrollReport.SetParameterValue("SSSdeduction", Payroll.GovernmentDeduction("SOCIAL SECURITY SYSTEM"))
        Else
            PayrollReport.SetParameterValue("SSSdeduction", 0)
        End If

        If chk_PAGIBIG.Checked = True Then
            PayrollReport.SetParameterValue("PAGIBIGdeduction", Payroll.GovernmentDeduction("PAGIBIG"))
        Else
            PayrollReport.SetParameterValue("PAGIBIGdeduction", 0)
        End If

        If chk_Philhealth.Checked = True Then
            PayrollReport.SetParameterValue("PHILHEALTHdeduction", Payroll.GovernmentDeduction("PHILHEALTH"))
        Else
            PayrollReport.SetParameterValue("PHILHEALTHdeduction", 0)
        End If



        PayrollReport.SetParameterValue("CutOffStart", Format(dt_CutOffStart.Value, "MMM dd, yyyy").ToUpper)
        PayrollReport.SetParameterValue("CutOffEnd", Format(dt_CutOffEnd.Value, "MMM dd, yyyy").ToUpper)

        CrystalReportViewer1.ReportSource = PayrollReport
    End Sub

    Private Sub GenerateAttendanceReport(ByVal StartDate As String, ByVal EndDate As String)
        SQL.AddParam("@Start", StartDate)
        SQL.AddParam("@End", EndDate)

        Dim DT1 As New DataTable
        SQL.ExecQuery("RETRIEVE_EMPLOYEE_WORK_HOURS_REPORT")
        DT1 = ApplyPeopleFilter(SQL.DBDT)

        Dim AttendanceReport As New Attendance_Report

        If SQL.HasException(True) Then Exit Sub




        'PayrollReport.SetDataSource(SQL.DBDT)
        AttendanceReport.Database.Tables("TBL_ATTENDANCE_INFORMATION").SetDataSource(DT1)





        AttendanceReport.SetParameterValue("CutOffStart", Format(dt_CutOffStart.Value, "MMM dd, yyyy").ToUpper)
        AttendanceReport.SetParameterValue("CutOffEnd", Format(dt_CutOffEnd.Value, "MMM dd, yyyy").ToUpper)

        CrystalReportViewer1.ReportSource = AttendanceReport
    End Sub

    Private Function CountValidMonthlyWorkDays() As Integer
        Dim retVal As Integer = 0
        Dim MonthyBasisStartDate As Date
        Dim MonthlyBasisEndDate As Date
        If dt_CutOffStart.Value.Day >= 11 And dt_CutOffStart.Value.Day <= 25 Then
            If dt_CutOffStart.Value.Month - 1 <= 0 Then
                MonthyBasisStartDate = dt_CutOffStart.Value.Year - 1 & "-" & (12).ToString & "-26"
                MonthlyBasisEndDate = dt_CutOffStart.Value.Year & "-" & (dt_CutOffStart.Value.Month).ToString & "-25"
            Else
                MonthyBasisStartDate = dt_CutOffStart.Value.Year & "-" & (dt_CutOffStart.Value.Month - 1).ToString & "-26"
                MonthlyBasisEndDate = dt_CutOffStart.Value.Year & "-" & (dt_CutOffStart.Value.Month).ToString & "-25"
            End If

        Else
            MonthyBasisStartDate = dt_CutOffStart.Value.Year & "-" & (dt_CutOffStart.Value.Month).ToString & "-26"
            If dt_CutOffStart.Value.Month + 1 > 12 Then
                MonthlyBasisEndDate = dt_CutOffStart.Value.Year + 1 & "-" & (dt_CutOffStart.Value.Month + 1 - 12).ToString & "-25"
            Else
                MonthlyBasisEndDate = dt_CutOffStart.Value.Year & "-" & (dt_CutOffStart.Value.Month + 1).ToString & "-25"
            End If

        End If

        For Each r As DataRow In SQL.DBDT.Rows
            retVal = (Payroll.TotalWorkDays(MonthyBasisStartDate, MonthlyBasisEndDate) - Payroll.YearlyHolidayCount(MonthyBasisStartDate, MonthlyBasisEndDate.AddDays(1))) - Payroll.EmergencyDayCount(MonthyBasisStartDate, MonthlyBasisEndDate.AddDays(1))
        Next

        Return retVal

    End Function


    Private Sub btn_Generate_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Generate.Click
        GenerateEmployeePayslip(dt_CutOffStart.Value.ToString, dt_CutOffEnd.Value.AddDays(1).ToString)
    End Sub

    Private Sub btn_GenerateAttendanceReport_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Guna2Button1.Click
        GenerateAttendanceReport(dt_CutOffStart.Value.ToString, dt_CutOffEnd.Value.AddDays(1).ToString)
    End Sub
    '================ PEOPLE FILTER (added Dec 2026) ================
    ' Rounded corners: the dark colour moves from the square background into the
    ' rounded fill, and the background becomes see-through so the corners show the panel.
    Private Sub RoundButton(ByVal b As Guna.UI2.WinForms.Guna2Button)
        If b.BackColor <> Color.Transparent Then b.FillColor = b.BackColor
        b.BackColor = Color.Transparent
        b.BorderRadius = Branding.CornerRadius
    End Sub

    Private Sub AddPeopleFilterButton()
        RoundButton(btn_Generate)
        RoundButton(Guna2Button1)
        ' Same look as the ATTENDANCE REPORT button, placed under it
        btn_Filter.Text = "PEOPLE: ALL"
        btn_Filter.Font = Guna2Button1.Font
        btn_Filter.ForeColor = Guna2Button1.ForeColor
        btn_Filter.FillColor = Guna2Button1.FillColor
        btn_Filter.BackColor = Guna2Button1.BackColor
        btn_Filter.BorderColor = Guna2Button1.BorderColor
        btn_Filter.BorderThickness = Guna2Button1.BorderThickness
        btn_Filter.BorderRadius = Guna2Button1.BorderRadius
        btn_Filter.Cursor = Cursors.Hand
        btn_Filter.Size = New Size(Guna2Button1.Width, 48)
        btn_Filter.Location = New Point(Guna2Button1.Left, Guna2Button1.Bottom + 8)
        Guna2GradientPanel1.Height = btn_Filter.Bottom + 8
        Guna2GradientPanel1.Controls.Add(btn_Filter)
        AddHandler btn_Filter.Click, AddressOf btn_Filter_Click
    End Sub

    Private Sub btn_Filter_Click(ByVal sender As Object, ByVal e As EventArgs)
        Using f As New Form_ReportFilter(filterIDs, filterDept)
            If f.ShowDialog(Me) = DialogResult.OK Then
                filterIDs = f.SelectedIDs
                filterDept = f.SelectedDepartment
                btn_Filter.Text = f.SummaryText
            End If
        End Using
    End Sub

    ' Keeps only the rows of the chosen people. Returns the table unchanged when no filter is set.
    Private Function ApplyPeopleFilter(ByVal dt As DataTable) As DataTable
        If dt Is Nothing OrElse Not dt.Columns.Contains("Employee_ID") Then Return dt
        If filterIDs.Count = 0 AndAlso filterDept = "" Then Return dt

        Dim allowed As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        If filterIDs.Count > 0 Then
            For Each id As String In filterIDs
                allowed.Add(id)
            Next
        Else
            ' Department only: look up who belongs to it (separate connection, so SQL.DBDT is untouched)
            Dim lookup As New SQLControl
            lookup.ExecQuery("RETRIEVE_EMPLOYEEINFO")
            If lookup.HasException(True) Then Return dt
            For Each r As DataRow In lookup.DBDT.Rows
                If r("Department").ToString.Trim.Equals(filterDept, StringComparison.OrdinalIgnoreCase) Then
                    allowed.Add(r("Employee_ID").ToString.Trim)
                End If
            Next
        End If

        Dim result As DataTable = dt.Clone()
        For Each r As DataRow In dt.Rows
            If allowed.Contains(r("Employee_ID").ToString.Trim) Then result.ImportRow(r)
        Next
        Return result
    End Function

End Class
