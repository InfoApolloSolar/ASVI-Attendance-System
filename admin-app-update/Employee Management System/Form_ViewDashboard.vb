Public Class Form_ViewDashboard

    Dim SQL As New SQLControl
    Private Sub Form_ViewDashboard_Shown(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Shown
        Panel_Monthly_Attendace_Report.Visible = True
    End Sub

    Private Sub Form_ViewDashboard_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Panel_Monthly_Attendace_Report.Visible = False
        For i As Integer = Now.Year To 1990 Step -1
            cmb_Year.Items.Add(i)
        Next
        cmb_Year.SelectedItem = Now.Year
    End Sub

    Private Sub LoadStatistics()

        ' Dec 2026: the top of the chart used to be "every active employee present on every
        ' working day" (e.g. 131 x 23 = 3013), so real numbers showed as flat lines.
        ' Now the top is the biggest real number of the year, rounded up, so the bars are visible.
        Dim late(12), under(12), present(12) As Double
        Dim biggest As Double = 0
        For i As Integer = 1 To 12
            Dim x As New Date(CInt(cmb_Year.SelectedItem), i, 1)
            Dim lastDay As Date = x.AddMonths(1).AddDays(-1)
            late(i) = GetTotalLateEmployee(x, lastDay)
            under(i) = GetTotalUndertimeEmployee(x, lastDay)
            present(i) = GetTotalPresetEmployee(x, lastDay)
            biggest = Math.Max(biggest, Math.Max(late(i), Math.Max(under(i), present(i))))
        Next

        Dim top As Double = NiceCeiling(biggest)
        lb_100.Text = top.ToString()
        lb_50.Text = (top / 2).ToString()

        Panel_Monthly_Attendace_Report.Controls.Clear()
        For i As Integer = 12 To 1 Step -1
            Dim c As New Control_Monthly_Attendance
            c.Dock = DockStyle.Left
            c.lb_Month.Text = MonthName(i, True).ToUpper

            c.prog_Late.Value = Percent(late(i), top)
            c.prog_Undertime.Value = Percent(under(i), top)
            c.prog_WorkHours.Value = Percent(present(i), top)

            c.tt_Value.SetToolTip(c.prog_Late, late(i).ToString())
            c.tt_Value.SetToolTip(c.prog_Undertime, under(i).ToString())
            c.tt_Value.SetToolTip(c.prog_WorkHours, present(i).ToString())

            Panel_Monthly_Attendace_Report.Controls.Add(c)
        Next
    End Sub

    ' Rounds up to a tidy number for the chart top: 7 -> 10, 43 -> 50, 260 -> 300, 0 -> 10
    Private Function NiceCeiling(ByVal v As Double) As Double
        If v <= 10 Then Return 10
        Dim p As Double = Math.Pow(10, Math.Floor(Math.Log10(v)))
        For Each m As Double In New Double() {1, 2, 2.5, 5, 10}
            If m * p >= v Then Return m * p
        Next
        Return 10 * p
    End Function

    Private Function Percent(ByVal v As Double, ByVal top As Double) As Integer
        If top <= 0 Then Return 0
        Return CInt(Math.Max(0, Math.Min(100, Math.Round(v / top * 100))))
    End Function

    Private Function GetTotalPresetEmployee(ByVal StartDate, ByVal EndDate) As Integer
        Dim retVal As Integer = 0

        SQL.AddParam("@StartDate", StartDate)
        SQL.AddParam("@EndDate", EndDate)

        SQL.ExecQuery("COUNT_TOTAL_PRESENT_EMPLOYEE")

        If SQL.HasException(True) Then retVal = 0

        For Each r As DataRow In SQL.DBDT.Rows
            retVal = Val(r("Total_Present_Employee").ToString)
        Next

        Return retVal
    End Function


    Private Function GetTotalLateEmployee(ByVal StartDate, ByVal EndDate) As Double
        Dim retVal As Double = 0

        SQL.AddParam("@StartDate", StartDate)
        SQL.AddParam("@EndDate", EndDate)

        SQL.ExecQuery("COUNT_TOTAL_LATE_EMPLOYEE")

        If SQL.HasException(True) Then retVal = 0

        For Each r As DataRow In SQL.DBDT.Rows
            retVal = Val(r("Total_Late_Employee").ToString)
        Next

        Return retVal
    End Function

    Private Function GetTotalUndertimeEmployee(ByVal StartDate, ByVal EndDate) As Double
        Dim retVal As Double = 0

        SQL.AddParam("@StartDate", StartDate)
        SQL.AddParam("@EndDate", EndDate)

        SQL.ExecQuery("COUNT_TOTAL_UNDERTIME_EMPLOYEE")

        If SQL.HasException(True) Then retVal = 0

        For Each r As DataRow In SQL.DBDT.Rows
            retVal = Val(r("Total_UnderTime_Employee").ToString)
        Next

        Return retVal
    End Function

    Private Function GetTotalActiveEmployee() As Integer
        Dim retVal As Integer = 0

        SQL.ExecQuery("COUNT_ALL_ACTIVE_EMPLOYEE")

        If SQL.HasException(True) Then retVal = 0

        For Each r As DataRow In SQL.DBDT.Rows
            retVal = Val(r("Total_Active_Employee").ToString)
        Next

        Return retVal
    End Function

    Public Function CountTotalWordDays(ByVal StartDate, ByVal EndDate) As Integer
        Dim retVal As Integer = 0

        SQL.AddParam("@StartDate", StartDate)
        SQL.AddParam("@EndDate", EndDate)

        SQL.ExecQuery("COUNT_TOTAL_WORKING_DAYS")

        If SQL.HasException(True) Then retVal = 0

        For Each r As DataRow In SQL.DBDT.Rows
            retVal = Val(r("Total_Work_Days"))
        Next

        Return retVal
    End Function


    Private Sub cmb_Year_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles cmb_Year.SelectedIndexChanged
        LoadStatistics()
    End Sub
End Class