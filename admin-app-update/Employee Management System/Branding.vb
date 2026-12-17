Imports System.IO
Imports System.Drawing.Drawing2D
Imports System.Reflection

''' <summary>
''' Company branding in one place. The logo and icon load from files beside the .exe,
''' so they can be replaced later without rebuilding the program:
'''   Application_Images\company_logo.png   (login screen logo, transparent PNG works best)
'''   Application_Images\company_icon.ico   (window and taskbar icon)
''' If a file is missing, the screen keeps its original image.
''' </summary>
Public Module Branding

    Public Const CompanyName As String = "APOLLO SOLAR VENTURES INC."
    Public Const SystemName As String = "EMPLOYEE MANAGEMENT SYSTEM"

    Public ReadOnly Property WindowTitle As String
        Get
            Return CompanyName & "  |  " & SystemName
        End Get
    End Property

    Private Function ImagesFolder() As String
        Return Path.Combine(Application.StartupPath, "Application_Images")
    End Function

    ''' <summary>Loads an image without locking the file, or returns Nothing.</summary>
    Public Function LoadCompanyLogo() As Image
        Dim file As String = Path.Combine(ImagesFolder(), "company_logo.png")
        If Not System.IO.File.Exists(file) Then Return Nothing
        Try
            Using fs As New FileStream(file, FileMode.Open, FileAccess.Read)
                Using img As Image = Image.FromStream(fs)
                    Return New Bitmap(img)
                End Using
            End Using
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

    Public Sub ApplyLogo(ByVal box As PictureBox)
        Dim logo As Image = LoadCompanyLogo()
        If logo IsNot Nothing Then
            box.Image = logo
            box.SizeMode = PictureBoxSizeMode.Zoom
        End If
    End Sub

    Public Sub ApplyIcon(ByVal frm As Form)
        Dim file As String = Path.Combine(ImagesFolder(), "company_icon.ico")
        If Not System.IO.File.Exists(file) Then Exit Sub
        Try
            frm.Icon = New Icon(file)
        Catch ex As Exception
        End Try
    End Sub

    '================ ROUNDED CORNERS (added Dec 2026) ================
    ' One switch for the whole program: every window, popup and control gets soft corners
    ' as soon as it opens. Nothing on any form needs changing.

    Public Const CornerRadius As Integer = 3

    Private Declare Function DwmSetWindowAttribute Lib "dwmapi.dll" (ByVal hwnd As IntPtr, ByVal attr As Integer, ByRef value As Integer, ByVal size As Integer) As Integer

    Private roundingStarted As Boolean = False
    Private ReadOnly roundedForms As New HashSet(Of Form)
    Private ReadOnly roundedMenus As New HashSet(Of ContextMenuStrip)
    Private ReadOnly clippedControls As New HashSet(Of Control)

    ''' <summary>Call once (login screen). Rounds every form the moment it is shown.</summary>
    Public Sub StartAutoRounding()
        If roundingStarted Then Exit Sub
        roundingStarted = True
        AddHandler Application.Idle, AddressOf RoundOpenForms
    End Sub

    Private Sub RoundOpenForms(ByVal sender As Object, ByVal e As EventArgs)
        Dim forms As New List(Of Form)
        For Each f As Form In Application.OpenForms
            forms.Add(f)
        Next
        For Each f As Form In forms
            If roundedForms.Contains(f) Then Continue For
            roundedForms.Add(f)
            AddHandler f.FormClosed, AddressOf RoundedFormClosed
            RoundControls(f)
            If f.TopLevel AndAlso f.IsHandleCreated Then RoundWindow(f.Handle)
        Next
    End Sub

    Private Sub RoundedFormClosed(ByVal sender As Object, ByVal e As FormClosedEventArgs)
        roundedForms.Remove(CType(sender, Form))
    End Sub

    ''' <summary>Windows 11 small rounded window corners. Older Windows ignores it.</summary>
    Public Sub RoundWindow(ByVal hwnd As IntPtr)
        Try
            Dim roundSmall As Integer = 3          ' DWMWCP_ROUNDSMALL
            DwmSetWindowAttribute(hwnd, 33, roundSmall, 4)   ' DWMWA_WINDOW_CORNER_PREFERENCE
        Catch ex As Exception
        End Try
    End Sub

    Public Sub RoundControls(ByVal parent As Control)
        For Each c As Control In parent.Controls
            RoundOne(c)
            If c.HasChildren AndAlso Not TypeOf c Is Form Then RoundControls(c)
        Next
    End Sub

    Private Sub RoundOne(ByVal c As Control)
        Try
            If TypeOf c Is Guna.UI2.WinForms.Guna2ImageButton Then
                ApplyPalette(c)
                ReplaceSquareIcon(CType(c, Guna.UI2.WinForms.Guna2ImageButton))
                ' calendar buttons sit on a dark square tile: round the tile too
                If c.Name.ToLower().Contains("calendar") Then ClipRounded(c)
                Exit Sub
            End If

            Dim t As Type = c.GetType()
            Dim radius As PropertyInfo = t.GetProperty("BorderRadius")
            Dim isButton As Boolean = t.Name.Contains("Button") OrElse TypeOf c Is Guna.UI2.WinForms.Guna2TextBox
            If TypeOf c Is Guna.UI2.WinForms.Guna2TextBox Then StopBeforeCalendar(c)
            Dim solidBack As Boolean = c.BackColor <> Color.Transparent AndAlso c.BackColor.A = 255
            Dim isDockedPanel As Boolean = t.Name.Contains("Panel") AndAlso c.Dock <> DockStyle.None
            If radius IsNot Nothing AndAlso radius.CanWrite AndAlso radius.PropertyType Is GetType(Integer) AndAlso Not isDockedPanel Then
                If isButton AndAlso solidBack Then
                    ' Buttons painted by their square background: move the colour into the rounded fill
                    Dim fill As PropertyInfo = t.GetProperty("FillColor")
                    If fill IsNot Nothing AndAlso fill.PropertyType Is GetType(Color) Then
                        If CType(fill.GetValue(c, Nothing), Color) = Color.Transparent Then fill.SetValue(c, c.BackColor, Nothing)
                        c.BackColor = Color.Transparent
                        solidBack = False
                    End If
                End If
                ' Anything still on a solid square background (e.g. coloured panels) is left exactly as it was
                If Not solidBack AndAlso CInt(radius.GetValue(c, Nothing)) < CornerRadius Then radius.SetValue(c, CornerRadius, Nothing)
            End If

            ' Small check boxes: 2 px
            For Each stateName As String In New String() {"CheckedState", "UncheckedState"}
                Dim sp As PropertyInfo = t.GetProperty(stateName)
                If sp Is Nothing Then Continue For
                Dim st As Object = sp.GetValue(c, Nothing)
                If st Is Nothing Then Continue For
                Dim br As PropertyInfo = st.GetType().GetProperty("BorderRadius")
                If br IsNot Nothing AndAlso br.CanWrite AndAlso br.PropertyType Is GetType(Integer) Then
                    If CInt(br.GetValue(st, Nothing)) < 2 Then br.SetValue(st, 2, Nothing)
                End If
            Next

            ApplyPalette(c)

            ' Plain Windows controls have no corner setting: clip them to a rounded shape
            If TypeOf c Is DateTimePicker Then
                RoundDatePicker(CType(c, DateTimePicker))
            ElseIf TypeOf c Is DataGridView OrElse TypeOf c Is ListBox OrElse t.Name = "CrystalReportViewer" Then
                ClipRounded(c)
            End If

            ' Right-click menus
            If c.ContextMenuStrip IsNot Nothing AndAlso Not roundedMenus.Contains(c.ContextMenuStrip) Then
                roundedMenus.Add(c.ContextMenuStrip)
                AddHandler c.ContextMenuStrip.Opened, AddressOf MenuOpened
            End If
        Catch ex As Exception
            ' never let a cosmetic change stop the program
        End Try
    End Sub

    '---- Date boxes ----
    Private Declare Function SendMessage Lib "user32.dll" Alias "SendMessageW" (ByVal hwnd As IntPtr, ByVal msg As Integer, ByVal wParam As IntPtr, ByVal lParam As IntPtr) As IntPtr
    Private Declare Function GetParent Lib "user32.dll" (ByVal hwnd As IntPtr) As IntPtr
    Private ReadOnly roundedDates As New List(Of DateTimePicker)
    Private ReadOnly paintedParents As New HashSet(Of Control)
    Private ReadOnly dateBorder As Color = Color.FromArgb(32, 37, 44)

    ' Windows draws the date box's square border itself. Hide it (clip 1 px inside), draw a
    ' rounded border on the panel behind instead, stop the box before its calendar button,
    ' and give the drop-down calendar rounded window corners.
    ' A date text box that runs underneath its calendar button: end it 4 px before the button
    Private Sub StopBeforeCalendar(ByVal box As Control)
        If box.Parent Is Nothing Then Exit Sub
        For Each s As Control In box.Parent.Controls
            If TypeOf s Is Guna.UI2.WinForms.Guna2ImageButton AndAlso s.Name.ToLower().Contains("calendar") _
               AndAlso s.Top < box.Bottom AndAlso s.Bottom > box.Top AndAlso s.Left > box.Left AndAlso s.Left < box.Right + 12 Then
                Dim newWidth As Integer = s.Left - 4 - box.Left
                If newWidth > 60 AndAlso newWidth <> box.Width Then box.Width = newWidth
                Exit Sub
            End If
        Next
    End Sub

    Private Sub RoundDatePicker(ByVal d As DateTimePicker)
        If roundedDates.Contains(d) OrElse d.Parent Is Nothing Then Exit Sub
        roundedDates.Add(d)
        ' Hidden helper pickers (tiny, behind a calendar button): only round their drop-down
        If d.Width < 60 Then
            AddHandler d.DropDown, AddressOf DateDropDown
            Exit Sub
        End If

        For Each s As Control In d.Parent.Controls
            If TypeOf s Is Guna.UI2.WinForms.Guna2ImageButton AndAlso s.Name.ToLower().Contains("calendar") _
               AndAlso s.Top < d.Bottom AndAlso s.Bottom > d.Top AndAlso s.Left > d.Left AndAlso s.Left < d.Right + 12 Then
                Dim newWidth As Integer = s.Left - 4 - d.Left
                If newWidth > 60 AndAlso newWidth < d.Width Then d.Width = newWidth
                Exit For
            End If
        Next

        ApplyDateRegion(d, EventArgs.Empty)
        AddHandler d.SizeChanged, AddressOf ApplyDateRegion
        AddHandler d.LocationChanged, Sub(s As Object, ev As EventArgs) CType(s, Control).Parent.Invalidate()
        AddHandler d.VisibleChanged, Sub(s As Object, ev As EventArgs) If CType(s, Control).Parent IsNot Nothing Then CType(s, Control).Parent.Invalidate()
        AddHandler d.DropDown, AddressOf DateDropDown
        AddHandler d.Disposed, Sub(s As Object, ev As EventArgs) roundedDates.Remove(CType(s, DateTimePicker))
        If Not paintedParents.Contains(d.Parent) Then
            paintedParents.Add(d.Parent)
            AddHandler d.Parent.Paint, AddressOf PaintDateBorders
        End If
        d.Parent.Invalidate()
    End Sub

    Private Sub ApplyDateRegion(ByVal sender As Object, ByVal e As EventArgs)
        Dim d As Control = CType(sender, Control)
        If d.Width < 8 OrElse d.Height < 8 Then Exit Sub
        Using p As GraphicsPath = RoundedPath(New Rectangle(1, 1, d.Width - 2, d.Height - 2), CornerRadius - 1)
            d.Region = New Region(p)
        End Using
        If d.Parent IsNot Nothing Then d.Parent.Invalidate()
    End Sub

    Private Sub PaintDateBorders(ByVal sender As Object, ByVal e As PaintEventArgs)
        Dim parent As Control = CType(sender, Control)
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
        Using pen As New Pen(dateBorder, 1)
            For Each d As DateTimePicker In roundedDates
                If d.Parent Is parent AndAlso d.Visible AndAlso d.Width >= 60 Then
                    Using p As GraphicsPath = RoundedPath(New Rectangle(d.Left, d.Top, d.Width - 1, d.Height - 1), CornerRadius)
                        e.Graphics.DrawPath(pen, p)
                    End Using
                End If
            Next
        End Using
    End Sub

    Private Sub DateDropDown(ByVal sender As Object, ByVal e As EventArgs)
        Try
            Dim d As DateTimePicker = CType(sender, DateTimePicker)
            Dim cal As IntPtr = SendMessage(d.Handle, &H1008, IntPtr.Zero, IntPtr.Zero)   ' DTM_GETMONTHCAL
            If cal <> IntPtr.Zero Then
                Dim popup As IntPtr = GetParent(cal)
                RoundWindow(If(popup <> IntPtr.Zero, popup, cal))
            End If
        Catch ex As Exception
        End Try
    End Sub

    Private Sub MenuOpened(ByVal sender As Object, ByVal e As EventArgs)
        RoundWindow(CType(sender, ToolStripDropDown).Handle)
    End Sub

    Private Function RoundedPath(ByVal r As Rectangle, ByVal radius As Integer) As GraphicsPath
        Dim d As Integer = radius * 2
        Dim p As New GraphicsPath
        p.AddArc(r.X, r.Y, d, d, 180, 90)
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90)
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90)
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90)
        p.CloseFigure()
        Return p
    End Function

    Private Sub ClipRounded(ByVal c As Control)
        ApplyRoundedRegion(c, EventArgs.Empty)
        If Not clippedControls.Contains(c) Then
            clippedControls.Add(c)
            AddHandler c.SizeChanged, AddressOf ApplyRoundedRegion
            AddHandler c.Disposed, Sub(s As Object, ev As EventArgs) clippedControls.Remove(CType(s, Control))
        End If
    End Sub

    Private Sub ApplyRoundedRegion(ByVal sender As Object, ByVal e As EventArgs)
        Dim c As Control = CType(sender, Control)
        If c.Width < 8 OrElse c.Height < 8 Then Exit Sub
        Using p As GraphicsPath = RoundedPath(New Rectangle(0, 0, c.Width, c.Height), CornerRadius)
            c.Region = New Region(p)
        End Using
    End Sub

    ' The window buttons and calendar buttons are pictures of square frames.
    ' Redraw them in the same colour and line style with rounded frames.
    Private Sub ReplaceSquareIcon(ByVal b As Guna.UI2.WinForms.Guna2ImageButton)
        Dim n As String = b.Name.ToLower()
        Dim kind As String = ""
        If n.Contains("minimize") Then
            kind = "min"
        ElseIf n.Contains("maximize") Then
            kind = "max"
        ElseIf n.Contains("close") Then
            kind = "close"
        ElseIf n.Contains("calendar") Then
            kind = "cal"
        End If
        If kind = "" OrElse b.Image Is Nothing OrElse b.Tag IsNot Nothing AndAlso b.Tag.Equals("rounded") Then Exit Sub

        ' Draw at the exact size shown, so the thin lines are not lost when shrunk.
        ' Some buttons are smaller than their image size (22 px button, 30 px image): use the
        ' smaller one, or the edges of the frame get cut off.
        Dim px As Integer = Math.Min(Math.Max(b.ImageSize.Width, b.ImageSize.Height), Math.Min(b.Width, b.Height))
        px = Math.Max(16, px)
        Dim img As Image = DrawRoundedIcon(kind, IconColour(b.Image), px)
        b.Image = img
        b.ImageSize = New Size(px, px)
        For Each stateName As String In New String() {"HoverState", "PressedState", "CheckedState"}
            Dim sp As PropertyInfo = b.GetType().GetProperty(stateName)
            If sp Is Nothing Then Continue For
            Dim st As Object = sp.GetValue(b, Nothing)
            If st Is Nothing Then Continue For
            Dim ip As PropertyInfo = st.GetType().GetProperty("Image")
            If ip IsNot Nothing AndAlso ip.CanWrite AndAlso ip.GetValue(st, Nothing) IsNot Nothing Then ip.SetValue(st, img, Nothing)
            Dim isz As PropertyInfo = st.GetType().GetProperty("ImageSize")
            If isz IsNot Nothing AndAlso isz.CanWrite AndAlso isz.PropertyType Is GetType(Size) Then
                Dim cur As Size = CType(isz.GetValue(st, Nothing), Size)
                If cur.Width > px OrElse cur.Height > px Then isz.SetValue(st, New Size(px, px), Nothing)
            End If
        Next
        If b.Tag Is Nothing Then b.Tag = "rounded"
    End Sub

    ' Average colour of the visible pixels of the old icon (white on dark screens, dark on light ones)
    Private Function IconColour(ByVal img As Image) As Color
        Try
            Dim bmp As New Bitmap(img)
            Dim r, g, bl, cnt As Long
            For y As Integer = 0 To bmp.Height - 1 Step 2
                For x As Integer = 0 To bmp.Width - 1 Step 2
                    Dim p As Color = bmp.GetPixel(x, y)
                    If p.A > 160 Then r += p.R : g += p.G : bl += p.B : cnt += 1
                Next
            Next
            bmp.Dispose()
            If cnt = 0 Then Return Color.White
            Return Color.FromArgb(CInt(r \ cnt), CInt(g \ cnt), CInt(bl \ cnt))
        Catch ex As Exception
            Return Color.White
        End Try
    End Function

    Private Function DrawRoundedIcon(ByVal kind As String, ByVal col As Color, ByVal size As Integer) As Image
        ' Designed on a 96 x 96 grid, drawn straight at the final size
        Dim bmp As New Bitmap(size, size)
        Using g As Graphics = Graphics.FromImage(bmp)
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.ScaleTransform(CSng(size / 96.0), CSng(size / 96.0))
            Using pen As New Pen(col, 7), br As New SolidBrush(col)
                pen.StartCap = LineCap.Round : pen.EndCap = LineCap.Round : pen.LineJoin = LineJoin.Round
                ' 10 px at 96 px = about 3 px at the 30 px size the icons are shown
                Dim frameTop As Integer = If(kind = "cal", 22, 9)
                Using p As GraphicsPath = RoundedPath(New Rectangle(9, frameTop, 78, 87 - frameTop), 10)
                    g.DrawPath(pen, p)
                End Using
                Select Case kind
                    Case "min"
                        g.DrawLine(pen, 27, 66, 69, 66)
                    Case "max"
                        Using p As GraphicsPath = RoundedPath(New Rectangle(27, 30, 42, 36), 5)
                            g.DrawPath(pen, p)
                        End Using
                        g.DrawLine(pen, 27, 42, 69, 42)
                    Case "close"
                        g.DrawLine(pen, 33, 33, 63, 63)
                        g.DrawLine(pen, 63, 33, 33, 63)
                    Case "cal"
                        ' rings start inside the image so they are not clipped at the top
                        g.DrawLine(pen, 31, 12, 31, 30)
                        g.DrawLine(pen, 65, 12, 65, 30)
                        g.DrawLine(pen, 9, 41, 87, 41)
                        For row As Integer = 0 To 2
                            For colN As Integer = 0 To 3
                                Using dot As GraphicsPath = RoundedPath(New Rectangle(24 + colN * 14, 50 + row * 11, 8, 7), 2)
                                    g.FillPath(br, dot)
                                End Using
                            Next
                        Next
                End Select
            End Using
        End Using
        Return bmp
    End Function

    '================ ASVI COLOURS (added Dec 2026) ================
    ' Navy for buttons, gold for highlights. Applied to every screen as it opens.
    Public ReadOnly Navy As Color = Color.FromArgb(8, 43, 81)          ' #082B51
    Public ReadOnly NavyHover As Color = Color.FromArgb(18, 64, 112)   ' a little lighter, for mouse-over
    Public ReadOnly NavyDark As Color = Color.FromArgb(4, 26, 50)      ' #041A32, window title bars
    Public ReadOnly Gold As Color = Color.FromArgb(246, 183, 25)       ' #F6B719
    Public ReadOnly Cream As Color = Color.FromArgb(245, 242, 234)     ' #F5F2EA

    Private ReadOnly goldIcons As New Dictionary(Of Image, Image)

    ' The original dark grey of the buttons (32,37,44 and similar)
    Private Function IsDarkGrey(ByVal c As Color) As Boolean
        If c.A < 255 Then Return False
        Dim mx As Integer = Math.Max(c.R, Math.Max(c.G, c.B))
        Dim mn As Integer = Math.Min(c.R, Math.Min(c.G, c.B))
        Return mx < 80 AndAlso mx - mn < 30
    End Function

    ' The original light blue (5,169,202) of popup buttons, headings and lines
    Private Function IsTeal(ByVal c As Color) As Boolean
        Return c.A = 255 AndAlso c.R < 40 AndAlso c.G > 140 AndAlso c.B > 170
    End Function

    ' The original slate blue (52,73,94) of header bars and table headers
    Private Function IsSlate(ByVal c As Color) As Boolean
        Return c.A = 255 AndAlso c.R = 52 AndAlso c.G = 73 AndAlso c.B = 94
    End Function

    ' The original black (28,28,29) of window title bars
    Private Function IsTitleBlack(ByVal c As Color) As Boolean
        Return c.A = 255 AndAlso c.R = 28 AndAlso c.G = 28 AndAlso c.B = 29
    End Function

    Private Function IsRed(ByVal c As Color) As Boolean
        Return c.A = 255 AndAlso c.R > 200 AndAlso c.G < 90 AndAlso c.B < 90
    End Function

    Private ReadOnly navyIcons As New Dictionary(Of Image, Image)
    Private ReadOnly creamIcons As New Dictionary(Of Image, Image)

    Private Function GoldIcon(ByVal img As Image) As Image
        Return TintIcon(img, Gold, goldIcons)
    End Function

    Private Function NavyIcon(ByVal img As Image) As Image
        Return TintIcon(img, Navy, navyIcons)
    End Function

    ' Same icon, painted one colour (keeps its shape and transparency)
    Private Function TintIcon(ByVal img As Image, ByVal col As Color, ByVal cache As Dictionary(Of Image, Image)) As Image
        If img Is Nothing Then Return Nothing
        If cache.ContainsKey(img) Then Return cache(img)
        Dim bmp As New Bitmap(img.Width, img.Height)
        Using g As Graphics = Graphics.FromImage(bmp)
            Dim cm As New Imaging.ColorMatrix(New Single()() { _
                New Single() {0, 0, 0, 0, 0}, _
                New Single() {0, 0, 0, 0, 0}, _
                New Single() {0, 0, 0, 0, 0}, _
                New Single() {0, 0, 0, 1, 0}, _
                New Single() {col.R / 255.0F, col.G / 255.0F, col.B / 255.0F, 0, 1}})
            Using ia As New Imaging.ImageAttributes
                ia.SetColorMatrix(cm)
                g.DrawImage(img, New Rectangle(0, 0, img.Width, img.Height), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia)
            End Using
        End Using
        cache(img) = bmp
        cache(bmp) = bmp
        Return bmp
    End Function

    ' Sets a Color property by name if the control has it (works for any Guna control)
    Private Function GetColour(ByVal o As Object, ByVal name As String, ByRef value As Color) As Boolean
        Dim p As PropertyInfo = o.GetType().GetProperty(name)
        If p Is Nothing OrElse p.PropertyType IsNot GetType(Color) Then Return False
        value = CType(p.GetValue(o, Nothing), Color)
        Return True
    End Function

    Private Sub SetColour(ByVal o As Object, ByVal name As String, ByVal value As Color)
        Dim p As PropertyInfo = o.GetType().GetProperty(name)
        If p IsNot Nothing AndAlso p.CanWrite AndAlso p.PropertyType Is GetType(Color) Then p.SetValue(o, value, Nothing)
    End Sub

    Private Sub ApplyPalette(ByVal c As Control)
        If TypeOf c Is Guna.UI2.WinForms.Guna2Button Then
            Dim b As Guna.UI2.WinForms.Guna2Button = CType(c, Guna.UI2.WinForms.Guna2Button)
            If b.ButtonMode = Guna.UI2.WinForms.Enums.ButtonMode.RadioButton AndAlso b.FillColor = Color.Transparent Then
                ' Side menu: the open page gets gold text, gold icon and a gold bar on the left
                b.CustomBorderThickness = New Padding(4, 0, 0, 0)
                b.CustomBorderColor = Color.Transparent
                b.CheckedState.CustomBorderColor = Gold
                b.CheckedState.ForeColor = Gold
                b.CheckedState.Image = GoldIcon(b.Image)
                b.HoverState.CustomBorderColor = Color.Transparent
                b.HoverState.ForeColor = Gold
                b.HoverState.Image = GoldIcon(b.Image)
            ElseIf IsDarkGrey(b.FillColor) Then
                ' Action buttons: navy, gold text and icon on mouse-over
                b.FillColor = Navy
                b.HoverState.FillColor = NavyHover
                b.HoverState.ForeColor = Gold
                b.HoverState.BorderColor = NavyHover
                If b.Image IsNot Nothing Then b.HoverState.Image = GoldIcon(b.Image)
                If IsDarkGrey(b.CheckedState.FillColor) Then b.CheckedState.FillColor = NavyHover
            ElseIf IsTeal(b.FillColor) Then
                ' Popup buttons (Camera, Browse, Register, Save...): navy with cream text and icon,
                ' gold text and icon on mouse-over (same as the other navy buttons)
                Dim original As Image = b.Image
                b.FillColor = Navy
                b.ForeColor = Cream
                If original IsNot Nothing Then b.Image = TintIcon(original, Cream, creamIcons)
                b.HoverState.FillColor = NavyHover
                b.HoverState.ForeColor = Gold
                b.HoverState.BorderColor = NavyHover
                If original IsNot Nothing Then b.HoverState.Image = GoldIcon(original)
            ElseIf IsRed(b.FillColor) AndAlso IsTeal(b.HoverState.FillColor) Then
                ' Cancel buttons stay red; mouse-over goes darker red instead of light blue
                b.HoverState.FillColor = Color.FromArgb(200, 35, 20)
                b.HoverState.BorderColor = Color.FromArgb(200, 35, 20)
            End If
        ElseIf TypeOf c Is Guna.UI2.WinForms.Guna2ImageButton Then
            ' Calendar buttons sit on a dark tile: make the tile navy
            If c.Name.ToLower().Contains("calendar") AndAlso IsDarkGrey(c.BackColor) Then c.BackColor = Navy
        ElseIf TypeOf c Is Guna.UI2.WinForms.Guna2CheckBox Then
            Dim k As Guna.UI2.WinForms.Guna2CheckBox = CType(c, Guna.UI2.WinForms.Guna2CheckBox)
            If IsDarkGrey(k.CheckedState.FillColor) Then k.CheckedState.FillColor = Navy
            If IsDarkGrey(k.CheckedState.BorderColor) Then k.CheckedState.BorderColor = Navy
        ElseIf TypeOf c Is Guna.UI2.WinForms.Guna2TextBox Then
            ' Text boxes: gold outline when pointed at or typed in
            Dim t As Guna.UI2.WinForms.Guna2TextBox = CType(c, Guna.UI2.WinForms.Guna2TextBox)
            t.HoverState.BorderColor = Gold
            t.FocusedState.BorderColor = Gold
        ElseIf TypeOf c Is DataGridView Then
            ' Table headers: navy
            Dim g As DataGridView = CType(c, DataGridView)
            If IsSlate(g.ColumnHeadersDefaultCellStyle.BackColor) Then
                g.ColumnHeadersDefaultCellStyle.BackColor = Navy
                g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Navy
            End If
            Dim themeP As PropertyInfo = c.GetType().GetProperty("ThemeStyle")
            If themeP IsNot Nothing Then
                Dim theme As Object = themeP.GetValue(c, Nothing)
                Dim hsP As PropertyInfo = If(theme Is Nothing, Nothing, theme.GetType().GetProperty("HeaderStyle"))
                If hsP IsNot Nothing Then
                    Dim hs As Object = hsP.GetValue(theme, Nothing)
                    Dim cur As Color
                    If hs IsNot Nothing AndAlso GetColour(hs, "BackColor", cur) AndAlso IsSlate(cur) Then SetColour(hs, "BackColor", Navy)
                End If
            End If
        Else
            ' Header bars (slate blue) -> navy; light-blue headings and lines -> gold
            Dim cur As Color
            If IsTitleBlack(c.BackColor) Then
                ' Window title bars and the main window's bottom strip: dark navy,
                ' and anything on them that shared the black
                c.BackColor = NavyDark
                For Each k As Control In c.Controls
                    If IsTitleBlack(k.BackColor) Then k.BackColor = NavyDark
                Next
            End If
            If IsSlate(c.BackColor) Then c.BackColor = Navy
            If GetColour(c, "FillColor", cur) AndAlso (IsSlate(cur) OrElse (IsTeal(cur) AndAlso c.GetType().Name.Contains("Separator"))) Then
                SetColour(c, "FillColor", If(IsSlate(cur), Navy, Gold))
            End If
            If IsTeal(c.ForeColor) Then c.ForeColor = Gold
        End If
    End Sub

End Module
