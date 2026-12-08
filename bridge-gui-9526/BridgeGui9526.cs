// PMS→公安网 v1.0, by daixu. GUI 完整版 (C# .NET Framework 4.0, WinForms, 32-bit)
// 中文, 扁平, 简洁. 无边框, 蓝渐变头当标题栏, 窗口 560 宽, 三个区块都有细边框.
// 圆角全部抗锯齿自己画: 按钮、区块、输入框、窗口边框都是自绘圆角, 不用 Region 裁按钮 (Region 裁出来有毛边).
// 三个区块: 设置 (一体机 IP + 触发文件 + 保存设置) / 自动 (监听制房卡 / 等待读卡 / 停止, 静默秒数和防重复分钟数都能在界面上改)
//         / 手动 (手动发送 + 悬浮窗). 没有快捷键, 没有使用备注.
//   模式 A 监听制房卡: 每 2 秒看一次 card.ini 修改时间 -> 变了就读 iDR210 一次 -> POST 到一体机 9526
//   模式 B 等待读卡: 一直等读卡器, 放上证就自动读一次 -> POST 到一体机 9526,
//                   发完静默 (不读卡, 给 PMS 读卡用), 静默后等证拿走, 再等下一张.
//   手动: 点手动发送 / 悬浮窗 -> 读卡一次 -> POST 到一体机 9526.
//         手动只等 2 秒: 2 秒内没读到证就停下, 不一直占读卡器,
//         悬浮窗显示灰色“未识别”, 主窗口状态也写“未识别”, 2 秒后悬浮窗变回平时.
//         证已经放好了再点, 点一次就发一次.
//   悬浮窗: 6 号磨砂白, 胶囊 144x56, 两头全圆, 永远在所有窗口最上层, 点一次就手动读卡一次, 可以随意拖动.
//   形象是 Grok Bot 那种圆团子: 正圆 + 两只白眼睛, Win7 用形状填色画, 不用表情字体, 不会变方框.
//   反馈: 平时白底蓝字蓝边 + 蓝圆团子, 按下去浅蓝灰, 读卡中浅橙底橙字“读卡中…”, 成功浅绿底绿字“已发送”,
//         失败浅红底红字“失败”, 1 秒后变回平时, 2 秒内没读到证浅灰底灰字“未识别” (3 个字), 2 秒后变回平时.
//   动态: 平时每 2.5 秒眨一下眼, 团子轻轻浮一下; 读卡中眼睛左右看; 成功团子蹦一下, 眼睛笑成弯弯;
//         失败团子摇一下头; 没读到不动. 动画每 16 毫秒一格, 约 60 帧.
//   帧率修法: Win7 默认 15.6 毫秒一格, 16 毫秒的 Timer 要 31 毫秒才走一格, 帧率只有 30 帧不到,
//         先调 timeBeginPeriod(1) 改成 1 毫秒一格, 16 毫秒才能准时走; 重画只让动画一个 Timer 调,
//         进度条和回弹只改数不调重画, 不然一格要重画两三次, 帧率反而掉下来.
//   手动区块右边有灰色注释: PMS先读卡, 再用悬浮窗读卡 (身份证不用重新拿放).
//   照片框没照片时中间显示灰色“照片”, 照片出来就把这两个字盖住.
//   状态后边的字按状态变颜色: 已发送绿, 发送失败 / 读卡失败红, 未识别灰,
//   监听 / 等待蓝, 静默 / 重复橙, 已停止深灰. “状态：”三个字本身不改色.
//   读卡加锁还在: 等待循环、等证拿走的轮询和手动(悬浮窗/按钮)不会同时读卡器, 一次只读一个.
//   三种读卡方式, 一次只能开一个: 监听制房卡 / 等待读卡 / 手动读卡(按钮、悬浮窗是一回事).
//   监听或等待开着, 手动先停一下: 点“停止”再手动读, 这样手动不会跟自动抢同一个读卡器.
//   固定人员 (2026-12-06 测试版): 悬浮窗右键不再隐藏, 改成弹出固定人员窗口,
//   点一个人就按现在那套发到一体机 9526, 不读卡.
//   无照片版试过: 一体机回 200 (19:06 示例人员, 记录号 EXAMPLE_RECORD_ID), 但公安网搜不到,
//   所以加了带照片版: 固定人员窗口里点“＋ 把刚读的证存为固定人员”, 先读一次这人的证,
//   照片 Base64 存到程序旁边 photos\<身份证号>.b64, 名单里加一行完整格式, 以后点他就带照片发,
//   跟正常读卡发过去的一模一样. 名单里没存过照片的人还是空着发, 窗口里会标“有照片”区分.
//   名单放在程序旁边 persons.txt, 一行一个人, 格式:
//   姓名|身份证号|性别(男/女)|生日YYYYMMDD|住址|发证机关|有效期开始YYYYMMDD|有效期结束YYYYMMDD|民族代码(可选, 默认01)
//   公安网手动录入没照片也能录, 但一体机 9526 的读卡接口原来要求 photo + face_compare,
//   所以这版只是拿一个真人试一次, 看一体机回不回 200, 再去公安网查有没有出现, 才能定论.
// 目标: 一体机 YOUR_TERMINAL_IP:9526, 不是创世电脑 8080.
//   先 POST /ifacebox/IDCardReceiveAndCompare, 连不上才试 /ifacebox/psb.
// 静默秒数和防重复分钟数在自动区块里改, 点保存设置写进 config.txt (silence= / duplicate=), 下次打开还是改过的数.
//   PollSeconds = 3, 等待读卡时每 3 秒试一次读卡器.
// 编译: build_gui9526.bat (csc 4.0, /platform:x86, winexe)
// 运行: 先把 sdtapi.dll + SavePhoto.dll 从 <READER_DLL_FOLDER> 拷到同一个文件夹, 再双击 BridgeGui9526.exe.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Forms;

public class BridgeForm9526 : Form
{
    // 静默秒数和防重复分钟数在界面上改, 不用改代码重新编, 保存在 config.txt 里.
    // PollSeconds = 等待读卡时每隔多少秒试一次读卡器. 现在是 3.
    int silenceSeconds = 30;
    double duplicateMinutes = 2;
    const int PollSeconds = 3;

    RoundedTextBox txtIp, txtTrigger, txtSilence, txtDuplicate;
    TextBox txtLog;
    Label lblStatus, lblStatusValue, lblCard, lblTitle, lblSub, lblSign, lblPhotoHint;
    PictureBox pic;
    RoundButton btnStart, btnWait, btnStop, btnManual, btnSave, btnFloat;
    Panel headerPanel;
    FloatBallForm floatForm;
    FixedPersonForm fixedForm;
    ClipboardWindowForm clipboardForm;
    NotifyIcon trayIcon;
    Point dragMouse, dragForm;
    bool draggingHeader = false;
    Thread monitorThread, waitThread;
    volatile bool running = false;
    volatile bool waiting = false;
    string LastIdCode = "";
    DateTime LastSendTime = DateTime.MinValue;
    IdCardReader.Card lastCard; // 最后一次读到的证 (带照片版存固定人员用)
    DateTime LastTrigger = DateTime.MinValue;
    DateTime LastDupLog = DateTime.MinValue;
    readonly object sendLock = new object();
    volatile bool manualBusy = false;
    volatile bool lastWasDuplicate = false;
    volatile bool lastNoCard = false;
    System.Windows.Forms.Timer keepAliveTimer;
    volatile bool keepAliveFailed = false;

    static RoundButton MkRoundBtn(string text, Color bg, Color fg)
    {
        RoundButton b = new RoundButton();
        b.Text = text; b.Bg = bg; b.ForeColor = fg;
        // 主窗口字体也揉一点: 按钮不加粗了, Regular, 跟悬浮窗一样.
        b.Font = new Font("Microsoft YaHei", 9.5F, FontStyle.Regular);
        return b;
    }

    // 圆角路径, 按钮、区块、输入框、窗口边框都用这个画, 抗锯齿.
    public static GraphicsPath RRect(int x, int y, int w, int h, int r)
    {
        GraphicsPath p = new GraphicsPath();
        p.AddArc(x, y, r * 2, r * 2, 180, 90);
        p.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90);
        p.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90);
        p.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
        p.CloseFigure();
        return p;
    }

    static Label MkLabel(string text, int left, int top, int width, float size, Color c)
    {
        Label l = new Label();
        l.Text = text; l.Left = left; l.Top = top; l.Width = width;
        l.Font = new Font("Microsoft YaHei", size);
        l.ForeColor = c; l.BackColor = Color.Transparent;
        return l;
    }

    public BridgeForm9526()
    {
        Text = "PMS→公安网 v1.0";
        Width = 560; Height = 640;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        Font = new Font("Microsoft YaHei", 9.5F);
        // 无边框：Windows 自带标题栏没了，蓝渐变头当标题栏，右上角自己画最小化和关闭。
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        try { if (File.Exists("bridge.ico")) Icon = new Icon("bridge.ico"); } catch { }

        Panel header = new Panel();
        headerPanel = header;
        header.Left = 0; header.Top = 0; header.Width = 560; header.Height = 60;
        header.BackColor = Color.FromArgb(30, 136, 229);
        // 蓝渐变: 左浅 (#1E88E5) 右深 (#1565C0), 横向. 版本号 v1.0 直接画在头上: 半透明的白底 + 白边圆角小牌子,
        // 看着像毛玻璃. Win7 窗口做不出真毛玻璃模糊, 只能做半透明牌子, 糊的那一下做不出来.
        header.Paint += delegate(object sender, PaintEventArgs pe) {
            try {
                pe.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, header.Width, header.Height), Color.FromArgb(30, 136, 229), Color.FromArgb(21, 101, 192), 0F)) pe.Graphics.FillRectangle(b, 0, 0, header.Width, header.Height);
                using (GraphicsPath path = RRect(416, 14, 58, 28, 14))
                using (SolidBrush fb = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) pe.Graphics.FillPath(fb, path);
                using (GraphicsPath path = RRect(416, 14, 58, 28, 14))
                using (Pen pen = new Pen(Color.FromArgb(140, 255, 255, 255), 1F)) pe.Graphics.DrawPath(pen, path);
                pe.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                using (Font f = new Font("Microsoft YaHei", 10F, FontStyle.Regular))
                using (SolidBrush tb = new SolidBrush(Color.White))
                {
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    pe.Graphics.DrawString("v1.0", f, tb, new RectangleF(416, 14, 58, 28), sf);
                }
                // 右上角 — ×: 不用两个字了, 两个字本身有大有小, 字体还不一样 (11 和 12).
                // 直接用同一支笔 (白, 2px) 在同一个 12×12 的框里画: — 是一条横线, × 是两条对角线,
                // 框一样大, 笔一样粗, 看着就一样大.
                using (Pen ip = new Pen(Color.White, 2F))
                {
                    ip.StartCap = System.Drawing.Drawing2D.LineCap.Round; ip.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                    pe.Graphics.DrawLine(ip, 486, 26, 498, 26);
                    pe.Graphics.DrawLine(ip, 522, 20, 534, 32);
                    pe.Graphics.DrawLine(ip, 534, 20, 522, 32);
                }
            } catch { }
        };
        lblTitle = new Label();
        lblTitle.Text = "PMS→公安网";
        lblTitle.Font = new Font("Microsoft YaHei", 15F, FontStyle.Regular);
        lblTitle.ForeColor = Color.White; lblTitle.BackColor = Color.Transparent;
        lblTitle.Left = 16; lblTitle.Top = 9; lblTitle.Width = 320;
        lblSub = new Label();
        lblSub.Text = "刷一次证，自动同步到公安网";
        lblSub.Font = new Font("Microsoft YaHei", 9F);
        lblSub.ForeColor = Color.FromArgb(255, 255, 255); lblSub.BackColor = Color.Transparent;
        lblSub.Left = 16; lblSub.Top = 36; lblSub.Width = 320;
        header.Controls.Add(lblTitle); header.Controls.Add(lblSub);
        // 按住蓝头拖动窗口。
        header.MouseDown += new MouseEventHandler(HeaderDown);
        header.MouseMove += new MouseEventHandler(HeaderMove);
        header.MouseUp += new MouseEventHandler(HeaderUp);
        lblTitle.MouseDown += new MouseEventHandler(HeaderDown);
        lblTitle.MouseMove += new MouseEventHandler(HeaderMove);
        lblTitle.MouseUp += new MouseEventHandler(HeaderUp);
        lblSub.MouseDown += new MouseEventHandler(HeaderDown);
        lblSub.MouseMove += new MouseEventHandler(HeaderMove);
        lblSub.MouseUp += new MouseEventHandler(HeaderUp);
        Controls.Add(header);

        // 设置区块: 两行, 第一行一体机 IP, 第二行触发文件 + 保存设置.
        RoundedPanel panelSettings = new RoundedPanel();
        panelSettings.Left = 16; panelSettings.Top = 72; panelSettings.Width = 528; panelSettings.Height = 104;
        panelSettings.BackColor = Color.FromArgb(250, 250, 250);
        panelSettings.Controls.Add(MkLabel("设置", 12, 8, 60, 10F, Color.FromArgb(33, 33, 33)));
        panelSettings.Controls.Add(MkLabel("一体机 IP", 12, 40, 70, 9.5F, Color.FromArgb(60, 60, 60)));
        txtIp = new RoundedTextBox(); txtIp.Left = 86; txtIp.Top = 32; txtIp.Width = 140; txtIp.Height = 32; txtIp.Text = "YOUR_TERMINAL_IP";
        panelSettings.Controls.Add(txtIp);
        panelSettings.Controls.Add(MkLabel("触发文件", 12, 76, 70, 9.5F, Color.FromArgb(60, 60, 60)));
        txtTrigger = new RoundedTextBox(); txtTrigger.Left = 86; txtTrigger.Top = 68; txtTrigger.Width = 300; txtTrigger.Height = 32;
        txtTrigger.Text = "C:\\Program Files (x86)\\Your PMS Vendor\\Your PMS\\card.ini";
        panelSettings.Controls.Add(txtTrigger);
        btnSave = MkRoundBtn("保存设置", Color.FromArgb(25, 118, 210), Color.White);
        btnSave.Left = 396; btnSave.Top = 66; btnSave.Width = 120; btnSave.Height = 36;
        btnSave.Click += delegate { SaveConfig(); Log("设置已保存。"); };
        panelSettings.Controls.Add(btnSave);
        Controls.Add(panelSettings);

        // 自动区块: 监听 / 等待 / 停止, 静默秒数和防重复分钟数都能在界面上改.
        RoundedPanel panelAuto = new RoundedPanel();
        panelAuto.Left = 16; panelAuto.Top = 186; panelAuto.Width = 528; panelAuto.Height = 114;
        panelAuto.BackColor = Color.FromArgb(245, 245, 245);
        panelAuto.Controls.Add(MkLabel("自动", 12, 8, 60, 10F, Color.FromArgb(33, 33, 33)));
        btnStart = MkRoundBtn("监听制房卡", Color.FromArgb(25, 118, 210), Color.White);
        btnStart.Left = 12; btnStart.Top = 34; btnStart.Width = 110; btnStart.Height = 36;
        btnStart.Click += delegate { StartMonitor(); };
        btnWait = MkRoundBtn("开始等待读卡", Color.FromArgb(0, 121, 107), Color.White);
        btnWait.Left = 132; btnWait.Top = 34; btnWait.Width = 130; btnWait.Height = 36;
        btnWait.Click += delegate { StartWait(); };
        btnStop = MkRoundBtn("停止", Color.FromArgb(240, 240, 240), Color.FromArgb(60, 60, 60));
        btnStop.Left = 272; btnStop.Top = 34; btnStop.Width = 70; btnStop.Height = 36;
        btnStop.Click += delegate { StopAll(); };
        panelAuto.Controls.Add(btnStart); panelAuto.Controls.Add(btnWait); panelAuto.Controls.Add(btnStop);
        panelAuto.Controls.Add(MkLabel("静默", 12, 84, 40, 9.5F, Color.FromArgb(60, 60, 60)));
        txtSilence = new RoundedTextBox(); txtSilence.Left = 52; txtSilence.Top = 78; txtSilence.Width = 50; txtSilence.Height = 32; txtSilence.Text = "30";
        panelAuto.Controls.Add(txtSilence);
        panelAuto.Controls.Add(MkLabel("秒", 106, 84, 30, 9.5F, Color.FromArgb(60, 60, 60)));
        panelAuto.Controls.Add(MkLabel("同一张证", 136, 84, 70, 9.5F, Color.FromArgb(60, 60, 60)));
        txtDuplicate = new RoundedTextBox(); txtDuplicate.Left = 206; txtDuplicate.Top = 78; txtDuplicate.Width = 50; txtDuplicate.Height = 32; txtDuplicate.Text = "2";
        panelAuto.Controls.Add(txtDuplicate);
        panelAuto.Controls.Add(MkLabel("分钟内不重复发", 260, 84, 120, 9.5F, Color.FromArgb(60, 60, 60)));
        Controls.Add(panelAuto);

        // 手动区块: 手动发送 + 悬浮窗.
        RoundedPanel panelManual = new RoundedPanel();
        panelManual.Left = 16; panelManual.Top = 310; panelManual.Width = 528; panelManual.Height = 76;
        panelManual.BackColor = Color.FromArgb(250, 250, 250);
        panelManual.Controls.Add(MkLabel("手动", 12, 8, 60, 10F, Color.FromArgb(33, 33, 33)));
        btnManual = MkRoundBtn("手动发送", Color.FromArgb(46, 125, 50), Color.White);
        btnManual.Left = 12; btnManual.Top = 32; btnManual.Width = 100; btnManual.Height = 36;
        btnManual.Click += delegate { ManualSend(); };
        btnFloat = MkRoundBtn("悬浮窗", Color.FromArgb(255, 143, 0), Color.White);
        btnFloat.Left = 122; btnFloat.Top = 32; btnFloat.Width = 100; btnFloat.Height = 36;
        btnFloat.Click += delegate { ToggleFloat(); };
        panelManual.Controls.Add(btnManual); panelManual.Controls.Add(btnFloat);
        Label lblManualNote = new Label();
        lblManualNote.Text = "注释：PMS先读卡，再用悬浮窗读卡\r\n（身份证不用重新拿放）";
        lblManualNote.Font = new Font("Microsoft YaHei", 9F);
        lblManualNote.ForeColor = Color.FromArgb(158, 158, 158);
        lblManualNote.BackColor = Color.Transparent;
        lblManualNote.Left = 238; lblManualNote.Top = 28; lblManualNote.Width = 278; lblManualNote.Height = 40;
        panelManual.Controls.Add(lblManualNote);
        Controls.Add(panelManual);

        RoundedPanel card = new RoundedPanel();
        card.Left = 16; card.Top = 396; card.Width = 400; card.Height = 80;
        card.BackColor = Color.FromArgb(245, 245, 245);
        // 状态分成两截: “状态：” 本身一直是深灰, 后边的字按状态变颜色.
        lblStatus = new Label();
        lblStatus.Text = "状态：";
        lblStatus.Font = new Font("Microsoft YaHei", 10F, FontStyle.Regular);
        lblStatus.ForeColor = Color.FromArgb(33, 33, 33);
        lblStatus.Left = 12; lblStatus.Top = 10; lblStatus.Width = 52;
        lblStatusValue = new Label();
        lblStatusValue.Text = "已停止";
        lblStatusValue.Font = new Font("Microsoft YaHei", 10F, FontStyle.Regular);
        lblStatusValue.ForeColor = Color.FromArgb(33, 33, 33);
        lblStatusValue.Left = 64; lblStatusValue.Top = 10; lblStatusValue.Width = 324;
        lblCard = new Label();
        lblCard.Text = "";
        lblCard.Font = new Font("Microsoft YaHei", 9.5F);
        lblCard.ForeColor = Color.FromArgb(90, 90, 90);
        lblCard.Left = 12; lblCard.Top = 40; lblCard.Width = 376;
        card.Controls.Add(lblStatus); card.Controls.Add(lblStatusValue); card.Controls.Add(lblCard);
        Controls.Add(card);

        RoundedPanel picBox = new RoundedPanel();
        picBox.Left = 428; picBox.Top = 396; picBox.Width = 100; picBox.Height = 80;
        picBox.BackColor = Color.FromArgb(250, 250, 250);
        // 照片框的四个角: 里面的 PictureBox 是方的, 原来只留 2 边, 四个角会伸出圆角路径外面.
        // 改成留 6 边, 四个角就收进圆角里面了, 照片还能看清.
        pic = new PictureBox(); pic.Left = 6; pic.Top = 6; pic.Width = 88; pic.Height = 68;
        pic.SizeMode = PictureBoxSizeMode.Zoom; pic.BorderStyle = BorderStyle.None;
        pic.BackColor = Color.FromArgb(250, 250, 250);
        picBox.Controls.Add(pic);
        // 照片占位: 没照片时中间显示灰色“照片”, 照片出来就把它盖住 (发照片时把这行字藏起来).
        lblPhotoHint = new Label();
        lblPhotoHint.Text = "照片";
        lblPhotoHint.Font = new Font("Microsoft YaHei", 11F);
        lblPhotoHint.ForeColor = Color.FromArgb(189, 189, 189);
        lblPhotoHint.BackColor = Color.Transparent;
        lblPhotoHint.Left = 6; lblPhotoHint.Top = 6; lblPhotoHint.Width = 88; lblPhotoHint.Height = 68;
        lblPhotoHint.TextAlign = ContentAlignment.MiddleCenter;
        picBox.Controls.Add(lblPhotoHint);
        lblPhotoHint.BringToFront();
        Controls.Add(picBox);

        Controls.Add(MkLabel("日志", 16, 486, 60, 9.5F, Color.FromArgb(60, 60, 60)));
        RoundedPanel logBox = new RoundedPanel();
        logBox.Left = 16; logBox.Top = 516; logBox.Width = 528; logBox.Height = 94;
        logBox.BackColor = Color.FromArgb(250, 250, 250);
        // 日志框里面的字离边框远一点: 上下左右各留 12.
        txtLog = new TextBox(); txtLog.Left = 12; txtLog.Top = 12; txtLog.Width = 504; txtLog.Height = 70;
        txtLog.Multiline = true; txtLog.ReadOnly = true; txtLog.ScrollBars = ScrollBars.Vertical;
        txtLog.BorderStyle = BorderStyle.None; txtLog.BackColor = Color.FromArgb(250, 250, 250);
        txtLog.Font = new Font("Microsoft YaHei", 9F);
        logBox.Controls.Add(txtLog);
        Controls.Add(logBox);
        lblSign = new Label();
        lblSign.Text = "by daixu · v1.0";
        lblSign.Font = new Font("Microsoft YaHei", 9F);
        lblSign.ForeColor = Color.FromArgb(150, 150, 150); lblSign.BackColor = Color.Transparent;
        lblSign.Left = 380; lblSign.Top = 618; lblSign.Width = 148; lblSign.TextAlign = ContentAlignment.MiddleRight;
        Controls.Add(lblSign);

        LoadConfig();
        Log("就绪。");
        ShowFloat();
        SetupTray();
        // 保活: 每 5 分钟连一下一体机 9526, 只连一下就断开, 不发任何客人数据, 不会往公安网发东西.
        // 放久了 9526 会睡, 连不上, 保活就是让它别睡那么死. 成功不写日志, 免得每 5 分钟刷一条,
        // 失败才写一条, 恢复了再写一条.
        try
        {
            keepAliveTimer = new System.Windows.Forms.Timer();
            keepAliveTimer.Interval = 5 * 60 * 1000;
            keepAliveTimer.Tick += delegate
            {
                try
                {
                    Thread th = new Thread(new ThreadStart(delegate { KeepAliveProbe(); }));
                    th.IsBackground = true;
                    th.Start();
                }
                catch { }
            };
            keepAliveTimer.Start();
        }
        catch { }
    }

    // 保活探一下: TCP 连一下 9526, 通了马上断开, 不发 HTTP, 不发客人数据.
    void KeepAliveProbe()
    {
        string ip = "YOUR_TERMINAL_IP";
        try { if (txtIp != null) { string t = txtIp.Text.Trim(); if (t.Length > 0) ip = t; } } catch { }
        bool ok = false;
        TcpClient client = null;
        try
        {
            client = new TcpClient();
            IAsyncResult ar = client.BeginConnect(ip, 9526, null, null);
            bool done = ar.AsyncWaitHandle.WaitOne(3000, false);
            if (done) { try { client.EndConnect(ar); ok = true; } catch { ok = false; } }
        }
        catch { ok = false; }
        finally { try { if (client != null) client.Close(); } catch { } }
        if (ok)
        {
            if (keepAliveFailed)
            {
                keepAliveFailed = false;
                Log("保活：一体机 9526 又连上了。");
            }
        }
        else
        {
            if (!keepAliveFailed) Log("保活：连不上一体机 " + ip + ":9526，可能睡了，下次发证时会多试几次。");
            keepAliveFailed = true;
        }
    }

    // 托盘: 点窗口右上角最小化“—”，主窗口收到托盘里，悬浮窗还继续工作。
    // 双击托盘图标恢复主窗口，右键托盘图标可以显示主窗口或退出。
    void SetupTray()
    {
        try
        {
            trayIcon = new NotifyIcon();
            trayIcon.Text = "PMS→公安网 v1.0";
            try { if (File.Exists("bridge.ico")) trayIcon.Icon = new Icon("bridge.ico"); else trayIcon.Icon = SystemIcons.Application; } catch { try { trayIcon.Icon = SystemIcons.Application; } catch { } }
            trayIcon.Visible = false;
            trayIcon.DoubleClick += delegate { RestoreFromTray(); };
            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripMenuItem showItem = new ToolStripMenuItem("显示主窗口");
            showItem.Click += delegate { RestoreFromTray(); };
            ToolStripMenuItem exitItem = new ToolStripMenuItem("退出");
            exitItem.Click += delegate { try { if (trayIcon != null) trayIcon.Visible = false; } catch { } Close(); };
            menu.Items.Add(showItem);
            menu.Items.Add(exitItem);
            trayIcon.ContextMenuStrip = menu;
        }
        catch { }
    }

    void MinimizeToTray()
    {
        try
        {
            Hide();
            ShowInTaskbar = false;
            if (trayIcon != null) trayIcon.Visible = true;
        }
        catch { }
    }

    void RestoreFromTray()
    {
        try
        {
            Show();
            WindowState = FormWindowState.Normal;
            ShowInTaskbar = true;
            if (trayIcon != null) trayIcon.Visible = false;
            Activate();
        }
        catch { }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized) MinimizeToTray();
    }

    void Log(string s)
    {
        if (InvokeRequired) { Invoke(new Action<string>(Log), s); return; }
        txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + " " + s + "\r\n");
        try { File.AppendAllText("bridge.log", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + s + "\r\n", Encoding.UTF8); } catch { }
    }

    // 状态后边的字按状态变颜色, 跟悬浮窗一个意思: 成功绿, 失败红, 没读到证灰, 等着 / 监听蓝, 静默 / 重复橙.
    // “状态：” 三个字本身不改色, 只变后边的字.
    static Color StatusColor(string s)
    {
        if (s == null) return Color.FromArgb(33, 33, 33);
        if (s.Contains("已发送")) return Color.FromArgb(46, 125, 50);
        if (s.Contains("失败") || s.Contains("没读到照片")) return Color.FromArgb(198, 40, 40);
        if (s.Contains("未识别") || s.Contains("未读到")) return Color.FromArgb(117, 117, 117);
        if (s.Contains("重复") || s.Contains("静默")) return Color.FromArgb(239, 108, 0);
        if (s.Contains("监听") || s.Contains("等待")) return Color.FromArgb(25, 118, 210);
        return Color.FromArgb(33, 33, 33);
    }

    void SetStatus(string s)
    {
        if (InvokeRequired) { Invoke(new Action<string>(SetStatus), s); return; }
        if (lblStatusValue != null)
        {
            lblStatusValue.Text = s;
            lblStatusValue.ForeColor = StatusColor(s);
        }
        else
        {
            lblStatus.Text = "状态：" + s;
        }
    }

    // 窗口细边框: 这圈线是封边用的, 就画在窗口最边上, 不往里缩. 注意: 窗口外形还要靠 Region 裁,
    // Windows 的 Region 裁剪本身是 1 位的, 四个角的外沿做不到网页上那种完全光滑,
    // 但画出来的这圈边线是抗锯齿的, 毛边会少很多.
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        try
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (GraphicsPath p = RRect(0, 0, Width - 1, Height - 1, 14))
            using (Pen pen = new Pen(Color.FromArgb(158, 158, 158), 2F)) e.Graphics.DrawPath(pen, p);
        }
        catch { }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        // 无边框圆角: 外形和画出来的边框用同一个 RRect 画法, 半径一致, 不然角上容易错位留黑点.
        try { Region = new Region(RRect(0, 0, Width, Height, 14)); } catch { }
    }

    bool InTitleIcon(MouseEventArgs e, int x0, int x1)
    {
        return e.Y >= 10 && e.Y < 42 && e.X >= x0 && e.X < x1;
    }

    void HeaderDown(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        // 右上角 — × 是直接画在头上的: 点到就执行, 不拖动. — 在 476-508, × 在 512-544.
        if (InTitleIcon(e, 476, 508)) { WindowState = FormWindowState.Minimized; return; }
        if (InTitleIcon(e, 512, 544)) { Close(); return; }
        draggingHeader = true;
        dragMouse = Cursor.Position;
        dragForm = new Point(Left, Top);
    }

    void HeaderMove(object sender, MouseEventArgs e)
    {
        if (!draggingHeader)
        {
            try
            {
                if (sender == headerPanel && (InTitleIcon(e, 476, 508) || InTitleIcon(e, 512, 544))) headerPanel.Cursor = Cursors.Hand;
                else if (sender == headerPanel) headerPanel.Cursor = Cursors.Default;
            }
            catch { }
            return;
        }
        Point cur = Cursor.Position;
        Left = dragForm.X + (cur.X - dragMouse.X);
        Top = dragForm.Y + (cur.Y - dragMouse.Y);
    }

    void HeaderUp(object sender, MouseEventArgs e)
    {
        draggingHeader = false;
    }

    void StartMonitor()
    {
        if (running) return;
        ReadSettings();
        waiting = false;
        try { LastTrigger = File.GetLastWriteTime(txtTrigger.Text); } catch { }
        running = true;
        btnManual.Enabled = false;
        SetStatus("监听制房卡中");
        Log("监听制房卡已开始，一体机 " + txtIp.Text + ":9526");
        monitorThread = new Thread(MonitorLoop);
        monitorThread.IsBackground = true;
        monitorThread.Start();
    }

    void StartWait()
    {
        if (waiting) return;
        ReadSettings();
        running = false;
        waiting = true;
        btnManual.Enabled = false;
        SetStatus("等待读卡中");
        Log("等待读卡已开始。");
        waitThread = new Thread(WaitLoop);
        waitThread.IsBackground = true;
        waitThread.Start();
    }

    void StopAll()
    {
        running = false;
        waiting = false;
        btnManual.Enabled = true;
        SetStatus("已停止");
        Log("已停止。");
    }

    // 悬浮窗: 显示 / 隐藏切换. 启动时自动显示一个.
    void ShowFloat()
    {
        if (floatForm == null || floatForm.IsDisposed)
        {
            floatForm = new FloatBallForm(this);
            floatForm.Show();
        }
        else if (!floatForm.Visible)
        {
            floatForm.Show();
        }
        floatForm.TopMost = true;
        btnFloat.Text = "隐藏悬浮窗";
    }

    public void HideFloat()
    {
        if (floatForm != null && !floatForm.IsDisposed) floatForm.Hide();
        btnFloat.Text = "悬浮窗";
    }

    void ToggleFloat()
    {
        if (floatForm != null && !floatForm.IsDisposed && floatForm.Visible) HideFloat();
        else ShowFloat();
    }

    // 固定人员: 从程序旁边的 persons.txt 读名单, 一行一个人.
    // 完整格式: 姓名|身份证号|性别(男/女)|生日YYYYMMDD|住址|发证机关|有效期开始YYYYMMDD|有效期结束YYYYMMDD|民族代码(可选, 默认01)
    // 简化格式 (公安网手动录入必填项只有姓名、性别、证件号、民族、住址、生日, 其他可空着试):
    //   姓名|身份证号|性别|生日YYYYMMDD|住址|民族代码(可选, 默认01)
    // 以 # 开头的行和空行跳过. 文件不存在或没有有效行, 弹窗口时会提示, 不崩.
    public System.Collections.Generic.List<CardScanSender.Guest> LoadFixedPersons()
    {
        System.Collections.Generic.List<CardScanSender.Guest> list = new System.Collections.Generic.List<CardScanSender.Guest>();
        try
        {
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "persons.txt");
            if (!File.Exists(file)) return list;
            foreach (string raw in File.ReadAllLines(file, Encoding.UTF8))
            {
                string line = (raw ?? "").Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                string[] p = line.Split('|');
                if (p.Length < 5) { Log("persons.txt 有一行格式不对, 已跳过: " + line); continue; }
                for (int i = 0; i < p.Length; i++) p[i] = p[i].Trim();
                CardScanSender.Guest g = new CardScanSender.Guest();
                g.Name = p[0]; g.IdCode = p[1]; g.Id = p[1];
                g.Sex = (p[2] == "女" || p[2] == "2") ? "2" : "1";
                g.Birthday = p[3]; g.Address = p[4];
                if (p.Length >= 8)
                {
                    // 完整格式: 后面是发证机关、有效期开始、有效期结束、民族代码
                    g.Department = p[5]; g.StartDate = p[6]; g.EndDate = p[7];
                    g.Nation = p.Length >= 9 && p[8].Length > 0 ? p[8] : "01";
                }
                else
                {
                    // 简化格式: 发证机关、有效期都空着, 第 6 个如果有就是民族代码
                    g.Department = ""; g.StartDate = ""; g.EndDate = "";
                    g.Nation = p.Length >= 6 && p[5].Length > 0 ? p[5] : "01";
                }
                g.PhotoBase64 = ""; // 手动录入没有照片, 先空着试一次
                // 带照片版: 这人以前读卡存过照片, 照片在 photos\<身份证号>.b64, 有就带上,
                // 发过去的 JSON 就跟正常读卡一模一样 (照片 + face_compare 都有).
                try
                {
                    string photoFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "photos", g.IdCode + ".b64");
                    if (File.Exists(photoFile)) g.PhotoBase64 = File.ReadAllText(photoFile, Encoding.UTF8).Trim();
                }
                catch { }
                list.Add(g);
            }
        }
        catch (Exception ex) { Log("读 persons.txt 失败: " + ex.Message); }
        return list;
    }

    // 悬浮窗右键弹固定人员窗口, 显示在悬浮窗旁边; 已打开就提到前面, 不重复开.
    public void ShowFixedPersons()
    {
        if (fixedForm != null && !fixedForm.IsDisposed && fixedForm.Visible)
        {
            fixedForm.BringToFront(); fixedForm.Activate(); return;
        }
        fixedForm = new FixedPersonForm(this);
        try
        {
            if (floatForm != null && !floatForm.IsDisposed && floatForm.Visible)
            {
                fixedForm.StartPosition = FormStartPosition.Manual;
                fixedForm.Location = new Point(floatForm.Left, floatForm.Top + floatForm.Height + 8);
            }
        }
        catch { }
        fixedForm.Show();
        fixedForm.TopMost = true;
    }

    // 固定人员发送: 不读卡, 不走 SendCard 的“没照片就不发”那道检查, 直接按现在那套发到一体机.
    // 手动一样: 点一次发一次, 不做 2 分钟防重复. 自动模式开着时先提示停掉, 别跟自动抢.
    public void SendFixedPerson(CardScanSender.Guest g)
    {
        if (running || waiting) { Log("自动模式开着, 固定人员先停一下: 点“停止”再发。"); SetStatus("自动模式开着"); return; }
        if (manualBusy) { Log("正在发送中, 稍等一下再点。"); return; }
        manualBusy = true;
        string tail = g.IdCode != null && g.IdCode.Length >= 4 ? g.IdCode.Substring(g.IdCode.Length - 4) : "";
        Log("固定人员发送 (" + (string.IsNullOrEmpty(g.PhotoBase64) ? "无照片测试" : "带照片") + "): " + g.Name + " ****" + tail);
        Thread th = new Thread(new ThreadStart(delegate
        {
            try
            {
                bool ok = false;
                lock (sendLock)
                {
                    try
                    {
                        string resp = SendToFacebox(txtIp.Text.Trim(), g);
                        Log("固定人员已发到一体机, 返回: " + resp);
                        SetStatus("已发送 " + DateTime.Now.ToString("HH:mm:ss"));
                        try { File.WriteAllText("status.json", "{\"last\":\"" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\",\"ok\":true}", Encoding.UTF8); } catch { }
                        ok = true;
                    }
                    catch (Exception ex)
                    {
                        Log("固定人员发到一体机失败: " + ex.Message);
                        SetStatus("发送失败");
                        try { File.WriteAllText("status.json", "{\"last\":\"" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\",\"ok\":false}", Encoding.UTF8); } catch { }
                    }
                }
                try
                {
                    if (floatForm != null && !floatForm.IsDisposed && floatForm.Visible)
                    {
                        if (ok) floatForm.SetSuccess(); else floatForm.SetFailed();
                    }
                    if (fixedForm != null && !fixedForm.IsDisposed && fixedForm.Visible) fixedForm.SetResult(ok ? "已发送, 请去公安网查一下有没有出现。" : "发送失败, 看主窗口日志。");
                }
                catch { }
            }
            finally { manualBusy = false; }
        }));
        th.IsBackground = true;
        th.Start();
    }

    // 把最后一次读到的证存为固定人员 (带照片版): 照片 Base64 存到 photos\<身份证号>.b64,
    // persons.txt 里加一行完整格式 (姓名|身份证号|性别|生日|住址|发证机关|有效期开始|有效期结束|民族代码).
    // 以后在固定人员窗口点这个人, 就会带照片发, 跟正常读卡发过去的一模一样.
    // 没读过证、或上次读卡没读到照片, 就不存, 写日志提醒先读一次证.
    public void SaveLastCardAsFixedPerson()
    {
        if (lastCard == null || string.IsNullOrEmpty(lastCard.Code))
        { Log("还没读过证: 先点“手动发送”读一次这人的证, 再存为固定人员。"); SetStatus("先读一次证"); return; }
        if (string.IsNullOrEmpty(lastCard.PhotoBase64))
        { Log("上次读卡没读到照片, 没存: 把证拿起重放, 读到照片再存。"); SetStatus("没读到照片, 重放再读"); return; }
        try
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "photos");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, lastCard.Code + ".b64"), lastCard.PhotoBase64, Encoding.UTF8);
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "persons.txt");
            string sex = lastCard.Gender == "女" ? "女" : "男";
            string nation = "01"; // 民族代码: 汉族 01, 跟现在正常读卡发过去的一样
            string line = lastCard.Name + "|" + lastCard.Code + "|" + sex + "|" + lastCard.BirthDay + "|" + lastCard.Address + "|" + lastCard.Agency + "|" + lastCard.ExpireStart + "|" + lastCard.ExpireEnd + "|" + nation;
            System.Collections.Generic.List<string> lines = new System.Collections.Generic.List<string>();
            if (File.Exists(file)) lines.AddRange(File.ReadAllLines(file, Encoding.UTF8));
            // 同一个人已经在名单里就替换掉那行, 不重复加.
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                string t = (lines[i] ?? "").Trim();
                if (t.Length == 0 || t.StartsWith("#")) continue;
                string[] p = t.Split('|');
                if (p.Length >= 2 && p[1].Trim() == lastCard.Code) lines.RemoveAt(i);
            }
            lines.Add(line);
            File.WriteAllLines(file, lines.ToArray(), Encoding.UTF8);
            string tail = lastCard.Code.Length >= 4 ? lastCard.Code.Substring(lastCard.Code.Length - 4) : "";
            Log("已存为固定人员 (带照片): " + lastCard.Name + " ****" + tail + ", 照片已存到 photos\\" + lastCard.Code + ".b64, 名单已更新。");
            SetStatus("已存为固定人员");
        }
        catch (Exception ex) { Log("存为固定人员失败: " + ex.Message); SetStatus("保存失败"); }
    }

    public string ClipboardText = "";

    public void SaveClipboardText(string s)
    {
        ClipboardText = s ?? "";
        try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "clipboard.txt"), ClipboardText, Encoding.UTF8); } catch { }
    }

    public string LoadClipboardText()
    {
        if (ClipboardText.Length > 0) return ClipboardText;
        try
        {
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "clipboard.txt");
            if (File.Exists(file)) ClipboardText = File.ReadAllText(file, Encoding.UTF8);
        }
        catch { }
        return ClipboardText;
    }

    public Point GetFloatLocation()
    {
        try { if (floatForm != null && !floatForm.IsDisposed) return floatForm.Location; } catch { }
        return new Point(-10000, -10000);
    }

    public FloatBallForm GetFloatForm()
    {
        return floatForm;
    }

    public void MoveFloatBy(int dx, int dy)
    {
        try
        {
            if (floatForm != null && !floatForm.IsDisposed && floatForm.Visible)
                floatForm.Location = new Point(floatForm.Location.X + dx, floatForm.Location.Y + dy);
        }
        catch { }
    }

    public bool IsFloatVisible()
    {
        try { return floatForm != null && !floatForm.IsDisposed && floatForm.Visible; } catch { return false; }
    }

    // 剪贴板 (2026-12-06): 悬浮窗右键改成弹剪贴板窗口, 不再弹固定人员窗口.
    // 固定人员那套代码还在 (LoadFixedPersons / SendFixedPerson / FixedPersonForm),
    // 只是右键入口改了, 以后想用再接回来.
    public void ShowClipboard()
    {
        // 右键是开关: 剪贴板没开就打开, 开着就关掉.
        if (clipboardForm != null && !clipboardForm.IsDisposed && clipboardForm.Visible)
        { try { clipboardForm.Close(); } catch { } return; }
        clipboardForm = new ClipboardWindowForm(this);
        try
        {
            if (floatForm != null && !floatForm.IsDisposed && floatForm.Visible)
            { clipboardForm.StartPosition = FormStartPosition.Manual; clipboardForm.Location = new Point(floatForm.Left, floatForm.Top + floatForm.Height + 8); }
        }
        catch { }
        clipboardForm.Show();
        clipboardForm.TopMost = true;
    }

    public void ShowLeaders()
    {
        if (clipboardForm == null || clipboardForm.IsDisposed || !clipboardForm.Visible) ShowClipboard();
        try { if (clipboardForm != null && !clipboardForm.IsDisposed) clipboardForm.ShowLeadersView(); } catch { }
    }

    // 领导名单: 程序旁边的 leaders.txt, 一行一个人:
    // 姓名|身份证号|地址|出生年月(1990-09-06 这种格式)
    // 以 # 开头的行和空行跳过.
    public System.Collections.Generic.List<LeaderInfo> LoadLeaders()
    {
        System.Collections.Generic.List<LeaderInfo> list = new System.Collections.Generic.List<LeaderInfo>();
        try
        {
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "leaders.txt");
            if (!File.Exists(file)) return list;
            foreach (string raw in File.ReadAllLines(file, Encoding.UTF8))
            {
                string line = (raw ?? "").Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                string[] p = line.Split('|');
                if (p.Length < 1 || p[0].Trim().Length == 0) { Log("leaders.txt 有一行格式不对, 已跳过: " + line); continue; }
                LeaderInfo li = new LeaderInfo();
                li.Name = p[0].Trim(); li.IdCode = p.Length >= 2 ? p[1].Trim() : "";
                li.Address = p.Length >= 3 ? p[2].Trim() : ""; li.Birth = p.Length >= 4 ? p[3].Trim() : "";
                list.Add(li);
            }
            Log("领导名单已加载: " + list.Count + " 人");
        }
        catch (Exception ex) { Log("读 leaders.txt 失败: " + ex.Message); }
        return list;
    }

    public void SaveLeader(LeaderInfo li)
    {
        try
        {
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "leaders.txt");
            string line = li.Name + "|" + li.IdCode + "|" + li.Address + "|" + li.Birth;
            System.Collections.Generic.List<string> lines = new System.Collections.Generic.List<string>();
            if (File.Exists(file)) lines.AddRange(File.ReadAllLines(file, Encoding.UTF8));
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                string t = (lines[i] ?? "").Trim();
                if (t.Length == 0 || t.StartsWith("#")) continue;
                string[] p = t.Split('|');
                if (p.Length >= 2 && p[1].Trim() == li.IdCode) lines.RemoveAt(i);
            }
            lines.Add(line);
            File.WriteAllLines(file, lines.ToArray(), Encoding.UTF8);
            Log("已添加领导: " + li.Name);
        }
        catch (Exception ex) { Log("保存领导失败: " + ex.Message); }
    }

    public void DeleteLeader(string name)
    {
        try
        {
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "leaders.txt");
            if (!File.Exists(file)) return;
            System.Collections.Generic.List<string> lines = new System.Collections.Generic.List<string>();
            foreach (string raw in File.ReadAllLines(file, Encoding.UTF8))
            {
                string line = (raw ?? "").Trim();
                if (line.Length == 0) continue;
                string[] p = line.Split('|');
                if (p.Length >= 1 && p[0].Trim() == name) continue;
                lines.Add(raw);
            }
            File.WriteAllLines(file, lines.ToArray(), Encoding.UTF8);
            Log("已删除领导: " + name);
        }
        catch (Exception ex) { Log("删除领导失败: " + ex.Message); }
    }

    public class LeaderInfo
    {
        public string Name;
        public string IdCode;
        public string Address;
        public string Birth; // 1990-09-06 这种格式, 直接复制用, 不转 YYYYMMDD
    }

    void MonitorLoop()
    {
        while (running)
        {
            try
            {
                DateTime t = File.GetLastWriteTime(txtTrigger.Text);
                if (t > LastTrigger)
                {
                    LastTrigger = t;
                    Log("触发：card.ini 变了 " + t);
                    SendOnce();
                }
            }
            catch (Exception ex) { Log("监听出错：" + ex.Message); }
            Thread.Sleep(2000);
        }
    }

    // 等待读卡主循环: 读卡器上有证就读一次, 发完静默 20 秒, 再等证拿走, 循环.
    // 轮询每 3 秒试一次 (PollSeconds), 试一次马上放开, 给 PMS 留空档.
    void WaitLoop()
    {
        while (waiting)
        {
            IdCardReader.Card card = null;
            bool dup = false;
            bool ok = false;
            lock (sendLock)
            {
                try { card = IdCardReader.Read(); } catch { card = null; }
                if (card != null && card.Code == LastIdCode && (DateTime.Now - LastSendTime).TotalMinutes < duplicateMinutes)
                {
                    dup = true;
                }
                else if (card != null)
                {
                    ok = SendCard(card);
                }
            }
            if (card == null) { Thread.Sleep(PollSeconds * 1000); continue; }
            if (dup)
            {
                if ((DateTime.Now - LastDupLog).TotalSeconds > 10)
                {
                    Log("重复：" + duplicateMinutes + " 分钟内已发过，已跳过。");
                    LastDupLog = DateTime.Now;
                }
                WaitForRemoval();
                continue;
            }
            if (!ok)
            {
                WaitForRemoval();
                continue;
            }
            SetStatus("静默 " + silenceSeconds + " 秒（PMS 读卡时间）");
            Log("已发，静默 " + silenceSeconds + " 秒，这 " + silenceSeconds + " 秒桥不读卡，你用 PMS 读卡。");
            for (int i = 0; i < silenceSeconds; i++)
            {
                if (!waiting) return;
                Thread.Sleep(1000);
            }
            Log(silenceSeconds + " 秒到了，继续等待读卡，请放下一张证。");
            SetStatus("等待读卡中");
            WaitForRemoval();
        }
    }

    // 等证拿走: 连续 2 次读不到才算拿走了, 避免一次读失败误判.
    // 如果已经换成新证了, 直接回去读新证. 每 3 秒试一次.
    // 这里的读卡也要加 sendLock: 不然它会和手动悬浮窗同时 InitComm 同一个读卡器.
    void WaitForRemoval()
    {
        int noCardCount = 0;
        while (waiting)
        {
            IdCardReader.Card c = null;
            lock (sendLock)
            {
                try { c = IdCardReader.Read(); } catch { c = null; }
            }
            if (c == null)
            {
                noCardCount++;
                if (noCardCount >= 2) return;
            }
            else
            {
                if (c.Code != LastIdCode) return;
                noCardCount = 0;
            }
            Thread.Sleep(PollSeconds * 1000);
        }
    }

    public void ManualSend()
    {
        if (running || waiting) { Log("自动模式开着，手动先停一下：点“停止”再手动读卡。"); return; }
        if (manualBusy) { Log("正在读卡发送中，稍等一下再点。"); return; }
        manualBusy = true;
        try { if (floatForm != null && !floatForm.IsDisposed && floatForm.Visible) floatForm.SetSending(); } catch { }
        Thread th = new Thread(new ThreadStart(delegate
        {
            try
            {
                bool ok = SendOnce(true);
                try
                {
                    if (floatForm != null && !floatForm.IsDisposed && floatForm.Visible)
                    {
                        if (lastNoCard) floatForm.SetNoCard();
                        else if (lastWasDuplicate) floatForm.SetNormal();
                        else if (ok) floatForm.SetSuccess();
                        else floatForm.SetFailed();
                    }
                }
                catch { }
            }
            finally { manualBusy = false; }
        }));
        th.IsBackground = true;
        th.Start();
    }

    string SendToFacebox(string ip, CardScanSender.Guest g)
    {
        string json = FaceboxSender9526.BuildJson(g);
        string[] urls = {
            "http://" + ip + ":9526/ifacebox/IDCardReceiveAndCompare",
            "http://" + ip + ":9526/ifacebox/psb"
        };
        // 放久了就不行, 是因为一体机那边睡了, 9526 一时不接, 不是桥这边旧连接的问题.
        // 以前每个地址只试两次, 中间隔 1 秒, 叫不醒它就直接报失败了, 还得你重新放证再发一次.
        // 现在改成 60 秒里一直试: 每轮两个地址各试一次, 试完等 5 秒再试下一轮, 醒了就发出去了, 不用重新放证.
        // 以前一体机回个非 200 也直接当成功返回了, 日志写“已发”, 公安网却没有.
        // 现在只有 200 才算发成功, 非 200 一律当失败, 继续试, 60 秒都失败才报“发送失败”.
        DateTime deadline = DateTime.Now.AddSeconds(60);
        int round = 0;
        while (true)
        {
            round++;
            for (int i = 0; i < urls.Length; i++)
            {
                try
                {
                    string resp = FaceboxSender9526.Post(urls[i], json);
                    if (resp != null && resp.StartsWith("200")) return resp;
                    Log("一体机返回不是 200 (" + urls[i] + ")：" + resp);
                }
                catch (WebException ex)
                {
                    HttpWebResponse hr = ex.Response as HttpWebResponse;
                    if (hr != null)
                    {
                        string t = "";
                        try { using (var r = new StreamReader(hr.GetResponseStream(), Encoding.UTF8)) t = r.ReadToEnd(); } catch { }
                        Log("一体机返回 " + (int)hr.StatusCode + " (" + urls[i] + ") body=" + t);
                    }
                    else
                    {
                        if (round == 1 && i == 0) Log("失败 (" + urls[i] + ")：" + ex.Message);
                    }
                }
                catch (Exception ex)
                {
                    if (round == 1 && i == 0) Log("失败 (" + urls[i] + ")：" + ex.Message);
                }
            }
            if (DateTime.Now >= deadline) break;
            Log("一体机没响应，第 " + round + " 轮没连上，5 秒后再试，不用重新放证。");
            Thread.Sleep(5000);
        }
        throw new Exception("两个 9526 地址都连不上，一体机 " + ip + ":9526（已试 60 秒）");
    }

    // 读到的证发一次, 成功返回 true, 失败返回 false. LastIdCode / LastSendTime 在这里更新.
    bool SendCard(IdCardReader.Card card)
    {
        LastIdCode = card.Code;
        lastCard = card; // 记下来, 固定人员窗口里“存为固定人员”就用这张证的照片
        LastSendTime = DateTime.Now;
        string tail = card.Code.Length >= 4 ? card.Code.Substring(card.Code.Length - 4) : "";
        if (InvokeRequired)
        {
            Invoke(new Action(delegate {
                lblCard.Text = card.Name + " ****" + tail;
                // 照片不要用 Image.FromFile 直接挂到 PictureBox 上：它会一直锁住 zp.bmp，
                // 下次读卡清 photo 目录时删不掉，旧照片就留下来被下一个人用了。
                // 现在先释放旧图，再把新照片复制一份 Bitmap，读完就关文件，锁马上放掉。
                try
                {
                    if (pic.Image != null) { Image old = pic.Image; pic.Image = null; old.Dispose(); }
                    if (card.PhotoFile != null && File.Exists(card.PhotoFile))
                    {
                        using (Image img = Image.FromFile(card.PhotoFile)) { pic.Image = new Bitmap(img); }
                    }
                    // 有照片就把灰色“照片”两个字盖住, 没照片就留着它.
                    if (lblPhotoHint != null) lblPhotoHint.Visible = (pic.Image == null);
                }
                catch { }
            }));
        }
        Log("读到证：" + card.Name + " ****" + tail);
        if (string.IsNullOrEmpty(card.PhotoBase64))
        {
            Log("警告：这次没读到新照片，不发。把证拿起重放，再读一次，千万别发上一张的照片。");
            SetStatus("没读到照片，重放再读");
            return false;
        }
        try
        {
            string resp = SendToFacebox(txtIp.Text.Trim(), IdCardReader.ToGuest(card));
            Log("已发到一体机，返回：" + resp);
            SetStatus("已发送 " + DateTime.Now.ToString("HH:mm:ss"));
            try { File.WriteAllText("status.json", "{\"last\":\"" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\",\"ok\":true}", Encoding.UTF8); } catch { }
            return true;
        }
        catch (Exception ex)
        {
            Log("发到一体机失败：" + ex.Message);
            SetStatus("发送失败");
            try { File.WriteAllText("status.json", "{\"last\":\"" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\",\"ok\":false}", Encoding.UTF8); } catch { }
            return false;
        }
    }

    // isManual=true 时不做 2 分钟防重复，手动点一次就发一次；监听/等待还是防重复。
    // 手动 (按钮 / 悬浮窗): 只等 2 秒. 2 秒内没读到证就停, 不一直占读卡器.
    // 每次读卡都是 InitComm -> 读一次 -> CloseComm, 读完马上放开, 两次读之间还停 0.5 秒,
    // 所以停下来以后 PMS 马上就能读, 不会被桥一直占着.
    bool SendOnce(bool isManual)
    {
        lastWasDuplicate = false;
        lastNoCard = false;
        if (isManual)
        {
            SetStatus("等待放证（2 秒）");
            Log("手动读卡：2 秒内没读到证就停。");
            DateTime start = DateTime.Now;
            int tries = 0;
            while ((DateTime.Now - start).TotalSeconds < 2)
            {
                tries++;
                bool done = false;
                bool ok = false;
                lock (sendLock)
                {
                    IdCardReader.Card card = null;
                    try { card = IdCardReader.Read(); }
                    catch (Exception ex)
                    {
                        if (tries == 1) Log("等证放上去：" + ex.Message);
                        card = null;
                    }
                    if (card != null)
                    {
                        done = true;
                        ok = SendCard(card);
                    }
                }
                if (done) return ok;
                if ((DateTime.Now - start).TotalSeconds >= 2) break;
                Thread.Sleep(500);
            }
            Log("没读到证：2 秒内没找到证，已停下，读卡器已放开。");
            SetStatus("未识别");
            lastNoCard = true;
            return false;
        }
        SetStatus("等待放证（60 秒）");
        Log("请把身份证放到读卡器上（60 秒内）。");
        for (int i = 0; i < 30; i++)
        {
            bool done = false;
            bool ok = false;
            lock (sendLock)
            {
                IdCardReader.Card card = null;
                try { card = IdCardReader.Read(); }
                catch (Exception ex)
                {
                    if (i == 0) Log("等证放上去：" + ex.Message);
                    card = null;
                }
                if (card != null)
                {
                    done = true;
                    if (!isManual && card.Code == LastIdCode && (DateTime.Now - LastSendTime).TotalMinutes < duplicateMinutes)
                    {
                        lastWasDuplicate = true;
                        Log("重复：" + duplicateMinutes + " 分钟内已发过，已跳过。");
                        SetStatus("重复，已跳过");
                    }
                    else
                    {
                        ok = SendCard(card);
                    }
                }
            }
            if (done) return ok;
            Thread.Sleep(2000);
        }
        Log("读卡失败：60 秒内没等到证。");
        SetStatus("读卡失败");
        return false;
    }

    bool SendOnce()
    {
        return SendOnce(false);
    }

    void LoadConfig()
    {
        try
        {
            foreach (string line in File.ReadAllLines("config.txt", Encoding.UTF8))
            {
                string[] p = line.Split(new[] { '=' }, 2);
                if (p.Length != 2) continue;
                if (p[0].Trim() == "chuangshi_ip") txtIp.Text = p[1].Trim();
                if (p[0].Trim() == "facebox_ip") txtIp.Text = p[1].Trim();
                if (p[0].Trim() == "trigger_file") txtTrigger.Text = p[1].Trim();
                if (p[0].Trim() == "silence") txtSilence.Text = p[1].Trim();
                if (p[0].Trim() == "duplicate") txtDuplicate.Text = p[1].Trim();
                ReadSettings();
            }
        }
        catch { }
    }

    // 从自动区块的两个输入框读数, 静默 0-300 秒, 防重复 0-60 分钟, 读不出就用原来的数.
    void ReadSettings()
    {
        try { int v = int.Parse(txtSilence.Text.Trim()); if (v >= 0 && v <= 300) silenceSeconds = v; } catch { }
        try { double v = double.Parse(txtDuplicate.Text.Trim()); if (v >= 0 && v <= 60) duplicateMinutes = v; } catch { }
        try { txtSilence.Text = silenceSeconds.ToString(); txtDuplicate.Text = duplicateMinutes.ToString(); } catch { }
    }

    void SaveConfig()
    {
        try
        {
            ReadSettings();
            File.WriteAllText("config.txt",
                "facebox_ip=" + txtIp.Text.Trim() + "\r\n"
                + "trigger_file=" + txtTrigger.Text.Trim() + "\r\n"
                + "silence=" + silenceSeconds + "\r\n"
                + "duplicate=" + duplicateMinutes + "\r\n", Encoding.UTF8);
        }
        catch (Exception ex) { Log("保存失败：" + ex.Message); }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        running = false;
        waiting = false;
        try { if (floatForm != null && !floatForm.IsDisposed) floatForm.Close(); } catch { }
        try { if (trayIcon != null) { trayIcon.Visible = false; trayIcon.Dispose(); } } catch { }
        base.OnFormClosing(e);
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new BridgeForm9526());
    }
}

// 圆角按钮: 不用 Button 了. Button 自己会画边框和焦点框, 点一个按钮, 别的按钮上就会多出线来,
// 有时候点一下又没了, 就是它在捣乱. 直接用 Control 自己画, 画什么就是什么, 不会多出线.
// 回车 / 空格也能点, 跟按钮一样用.
public class RoundButton : Control
{
    public Color Bg = Color.FromArgb(25, 118, 210);
    bool mouseDown = false;
    public RoundButton()
    {
        Cursor = Cursors.Hand;
        Font = new Font("Microsoft YaHei", 9.5F, FontStyle.Regular);
        TabStop = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        DoubleBuffered = true;
    }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { mouseDown = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { mouseDown = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnMouseLeave(EventArgs e) { mouseDown = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
        base.OnKeyDown(e);
    }
    // 底色先用父级底色铺满, 不然圆角外面的四个角会留黑底.
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        try
        {
            Color c = Color.White;
            if (Parent != null) c = Parent.BackColor;
            using (SolidBrush b = new SolidBrush(c)) e.Graphics.FillRectangle(b, ClientRectangle);
        }
        catch { base.OnPaintBackground(e); }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        try
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            // 先用父级底色铺满整个方块, 不然圆角外面的四个角会留黑底.
            Color parentBg = Color.White;
            try { if (Parent != null) parentBg = Parent.BackColor; } catch { }
            using (SolidBrush pb = new SolidBrush(parentBg)) e.Graphics.FillRectangle(pb, ClientRectangle);
            Color bg = mouseDown ? ControlPaint.Dark(Bg, 0.15F) : Bg;
            Color fg = ForeColor;
            if (!Enabled) { bg = Color.FromArgb(200, 200, 200); fg = Color.FromArgb(120, 120, 120); }
            // 底色和边框都往里缩 1 画, 1px 的笔就整根画在里面, 不会被窗口边裁掉一半, 线就实了.
            using (GraphicsPath p = BridgeForm9526.RRect(1, 1, Width - 2, Height - 2, 9))
            using (SolidBrush b = new SolidBrush(bg)) e.Graphics.FillPath(b, p);
            // 边框也自己画, 跟底色同一个圆角路径, 颜色比底色深一点. 停止那种浅灰按钮没有这圈边就看不出是个按钮.
            using (GraphicsPath p = BridgeForm9526.RRect(1, 1, Width - 2, Height - 2, 9))
            using (Pen pen = new Pen(ControlPaint.Dark(bg, 0.12F), 1F)) e.Graphics.DrawPath(pen, p);
            // 按钮字也用 ClearType 画, 不用 TextRenderer 了. TextRenderer 跟系统走, 系统 ClearType 没开就毛.
            // DrawString + ClearTypeGridFit 是强制 ClearType, 跟悬浮窗的字一个画法, 边上就顺了.
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush tb = new SolidBrush(fg))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                e.Graphics.DrawString(Text, Font, tb, ClientRectangle, sf);
            }
        }
        catch { }
    }
}

// 圆角区块: 自己画圆角边框和底色, 抗锯齿, 不用 BorderStyle.FixedSingle (那是方的).
public class RoundedPanel : Panel
{
    public int Radius = 12;
    public Color BorderColor = Color.FromArgb(189, 189, 189);
    public RoundedPanel() { DoubleBuffered = true; }
    // 圆角外面的四个角先用父级底色铺满, 不然会留黑底. 不能留空, 空着就是黑的.
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        try
        {
            Color c = Color.White;
            if (Parent != null) c = Parent.BackColor;
            using (SolidBrush b = new SolidBrush(c)) e.Graphics.FillRectangle(b, ClientRectangle);
        }
        catch { base.OnPaintBackground(e); }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        try
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (GraphicsPath p = BridgeForm9526.RRect(0, 0, Width - 1, Height - 1, Radius))
            using (SolidBrush b = new SolidBrush(BackColor)) e.Graphics.FillPath(b, p);
            using (GraphicsPath p = BridgeForm9526.RRect(0, 0, Width - 1, Height - 1, Radius))
            using (Pen pen = new Pen(BorderColor, 1F)) e.Graphics.DrawPath(pen, p);
        }
        catch { }
        base.OnPaint(e);
    }
}

// 圆角输入框: 无边框的 TextBox 套在圆角框里画出来, 抗锯齿.
public class RoundedTextBox : Panel
{
    TextBox inner;
    public RoundedTextBox()
    {
        DoubleBuffered = true;
        BackColor = Color.White;
        inner = new TextBox();
        // 单行 TextBox 不认 Height, 会按字体自己长高 (10 号字约 23 高), 28 高的框里 Top 5 放下去正好盖住下边框,
        // 静默 30 秒那两个小框的下边框就是这么没的. 改成多行, Height 就认了, 回车拦住不用.
        inner.Multiline = true;
        inner.AutoSize = false;
        inner.KeyDown += delegate(object s2, KeyEventArgs ke) { if (ke.KeyCode == Keys.Enter) ke.SuppressKeyPress = true; };
        inner.BorderStyle = BorderStyle.None;
        inner.Font = new Font("Microsoft YaHei", 10F);
        inner.BackColor = Color.White;
        // 里面的输入框离边框远一点: 左右各留 10, 上下各留 7, 字就不会贴着边框, 下边框也不会被盖住.
        inner.Left = 10; inner.Top = 7;
        Controls.Add(inner);
        Resize += delegate { try { inner.Width = Width - 20; inner.Height = Height - 14; } catch { } };
    }
    public override string Text { get { return inner.Text; } set { inner.Text = value; } }
    // 圆角外面的四个角先用父级底色铺满, 不然会留黑底. 不能留空, 空着就是黑的.
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        try
        {
            Color c = Color.White;
            if (Parent != null) c = Parent.BackColor;
            using (SolidBrush b = new SolidBrush(c)) e.Graphics.FillRectangle(b, ClientRectangle);
        }
        catch { base.OnPaintBackground(e); }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        try
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            // 边框往里缩 1 画, 1px 的笔就整根画在里面, 不会被裁掉一半, 下边框就不会看着没了.
            using (GraphicsPath p = BridgeForm9526.RRect(1, 1, Width - 2, Height - 2, 7))
            using (SolidBrush b = new SolidBrush(Color.White)) e.Graphics.FillPath(b, p);
            using (GraphicsPath p = BridgeForm9526.RRect(1, 1, Width - 2, Height - 2, 7))
            using (Pen pen = new Pen(Color.FromArgb(189, 189, 189), 1F)) e.Graphics.DrawPath(pen, p);
        }
        catch { }
        base.OnPaint(e);
    }
}

// 悬浮窗: 6 号磨砂白, 胶囊 144x56, 两头全圆 (原来 176 宽长方形, “未读到证件”改成“未识别”后先窄到 160 再窄到 144,
//   胶囊高 56, 半径 28, 两头全圆), 永远在所有窗口最上层, 点一次就手动读卡一次, 可以随意拖动, 右键弹剪贴板窗口 (2026-12-06, 以前是右键隐藏/固定人员).
//   白底留着, 只换颜色: 平时白底蓝字蓝边, 按下去浅蓝灰, 读卡中浅橙底橙字,
//   成功浅绿底绿字, 失败浅红底红字, 1 秒后变回平时,
//   2 秒内没读到证浅灰底灰字“未识别”, 一行放下, 2 秒后变回平时.
//   没读到证就停, 不会一直显示“读卡中…”占读卡器.
//   变柔: 字不加粗了 (Regular, 不是 Bold), 平时蓝色也放浅到 #1E88E5, 看着没那么硬.
//   形象: Grok Bot 那种圆团子, 正圆 + 两只白眼睛, 团子颜色跟着状态换:
//   平时蓝, 读卡中橙, 成功绿, 失败红, 没读到灰. 眼睛形状也跟着换: 平时竖椭圆, 成功笑成弯弯, 没读到横着平.
//   宠物表情 (平时随机, 3-8 秒换一个, 动 1.5 秒就回平时, 读卡中/成功/失败不抢):
//   思考 (眼睛往上看 + 头歪一边 + 黄问号), 难过 (眼睛耷拉 + 身子往下沉 + 蓝水滴),
//   生气 (眼睛斜着 + 身子左右摇 + 红感叹号), 无聊 (眼睛半闭 + 身子左右晃 + Z),
//   大笑 (眼睛眯成弯弯 + 身子像果冻一样挤压 + 音符). 爱心那个不要了, 删了.
//   表情和身体一起动: 眼睛在动, 团子身体也跟着动一点, 像真的活着一样.
//   团子外面的小东西: 跟着表情换, 都是形状画的, 不是 emoji, Win7 能显示. 问号、感叹号、Z 是 ASCII, 雅黑里有;
//   水滴、放大镜、对勾、音符都是圆、线、三角画的, 不用 emoji 字符, 不会变方框.
//   平时还一直在呼吸 (团子 3 秒一胀一缩), 眨眼, 眼睛看来看去, 闲久了会困.
//   按下去回弹: 点下去整个悬浮窗缩到 95% (137x53), 松手每 16 毫秒走一步, 6 步弹回 144x56, 约 100 毫秒.
//   读卡中进度条: 点“读卡”后 2 秒内, 浅橙从左往右一点点填满, 正好是等证的 2 秒,
//   填满前读到就变绿, 填满还没读到就变灰“未识别”. 进度条每 16 毫秒走一格, 约 60 帧, 125 格走完 2 秒.
//   以前是 50 毫秒一格, 20 帧, 看着一跳一跳的, 帧率低就是这个原因.
//   帧率: Win7 默认 15.6 毫秒一格, 16 毫秒的 Timer 要 31 毫秒才走一格, 先调 timeBeginPeriod(1) 改成 1 毫秒一格,
//   重画只让动画一个 Timer 调, 进度条和回弹只改数不调重画; 成功蹦的高度从 5 加到 8, 跳得看得见.
//   毛边根治: 以前用 Region 裁圆角, Region 只有 1 位, 四个角放大看就是一格一格的台阶, 怎么画都盖不住.
//   现在改成分层窗口 (WS_EX_LAYERED + UpdateLayeredWindow), 不用 Region 裁了,
//   整个悬浮窗先画到一张 32 位带透明通道的图上, 四个角的像素可以半透明, 再整张贴到屏幕上,
//   角上就能像网页上那样平滑, 没有台阶. 代价: 不能再用 Label 画字, 字是直接画到图上的,
//   窗口本身不走普通 OnPaint, 改动都走 UpdateLayered() 重画整张图.
//   如果这版在前台电脑上出问题 (比如悬浮窗不显示、点不了、拖不动), 直接用回旧包 bridge-gui-9526-before-layered.zip, 不用改别的.
public class FloatBallForm : Form
{
    // 分层窗口 API: WS_EX_LAYERED + UpdateLayeredWindow, 每像素带透明通道, 四个角可以半透明, 没有 Region 的 1 位台阶.
    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int x; public int y; public POINT(int x, int y) { this.x = x; this.y = y; } }
    [StructLayout(LayoutKind.Sequential)]
    struct SIZE { public int cx; public int cy; public SIZE(int cx, int cy) { this.cx = cx; this.cy = cy; } }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct BLENDFUNCTION { public byte BlendOp; public byte BlendFlags; public byte SourceConstantAlpha; public byte AlphaFormat; }
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll", SetLastError = true)]
    static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [DllImport("gdi32.dll", SetLastError = true)]
    static extern IntPtr CreateCompatibleDC(IntPtr hDC);
    [DllImport("gdi32.dll", SetLastError = true)]
    static extern bool DeleteDC(IntPtr hDC);
    [DllImport("gdi32.dll", SetLastError = true)]
    static extern IntPtr SelectObject(IntPtr hDC, IntPtr hgdiobj);
    [DllImport("gdi32.dll", SetLastError = true)]
    static extern bool DeleteObject(IntPtr hObject);
    // 帧率: Win7 默认系统时钟是 15.6 毫秒一格, 16 毫秒的 Timer 实际要 31 毫秒才走一格, 帧率只有 30 帧不到,
    // 还被重画拖得更慢, 看着就是一跳一跳的. timeBeginPeriod(1) 把系统时钟改成 1 毫秒一格, 16 毫秒的 Timer 才能准时走.
    [DllImport("winmm.dll", SetLastError = true)]
    static extern int timeBeginPeriod(int uPeriod);
    [DllImport("winmm.dll", SetLastError = true)]
    static extern int timeEndPeriod(int uPeriod);

    BridgeForm9526 main;
    string curText = "读卡";
    Font curFont;
    Point downMouse, downForm;
    bool dragging = false;
    bool moved = false;
    bool pressed = false;
    int state = 0; // 0 平时白底蓝字, 1 读卡中浅橙, 2 成功浅绿, 3 失败浅红, 4 没读到证件浅灰
    System.Windows.Forms.Timer backTimer;
    System.Windows.Forms.Timer progressTimer;
    System.Windows.Forms.Timer reboundTimer;
    System.Windows.Forms.Timer animTimer;
    float readProgress = 0F;
    bool isShrunk = false;
    int reboundStep = 0;
    int animTick = 0;
    // 宠物表情: 平时随机, 2-5 秒换一个, 动 3 秒就回平时 (原来 1.5 秒太短, 看着一闪就没了). 10 思考, 11 难过, 12 生气, 13 无聊, 15 大笑. 0 是平时.
    int petExpr = 0;
    DateTime petUntil = DateTime.MinValue;
    DateTime petNextTime = DateTime.MinValue;
    Random petRand = new Random();
    Bitmap layerBmp = null;
    // 卡死原因: 上一版改成后台线程调 UpdateLayered(), 和 UI 线程的 SetState/OnResize 同时抢同一张 layerBmp,
    // Bitmap 不是线程安全的, 两边一起画就崩, 点读卡时 UI 线程正忙着读卡, 更容易撞上. 改回 UI 线程一个 Timer, 不再开后台线程.
    // 宽高位置还是用缓存字段, 但只在 UI 线程里读写, 不跨线程.
    int floatW = 144;
    int floatH = 56;
    int floatLeft = 100;
    int floatTop = 100;
    object updateLock = new object();
    bool updating = false;

    // 分层窗口: ExStyle 加 WS_EX_LAYERED, 不用 Region 裁圆角了.
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x00080000;
            return cp;
        }
    }

    public FloatBallForm(BridgeForm9526 owner)
    {
        main = owner;
        Width = 144; Height = 56;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
        BackColor = Color.White;
        DoubleBuffered = true;
        try
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Left = wa.Right - 166;
            Top = wa.Top + wa.Height / 2 - 28;
        }
        catch { Left = 100; Top = 100; }
        floatW = Width; floatH = Height; floatLeft = Left; floatTop = Top;
        // 字体揉一点: 不加粗了, Regular, 平时蓝色放浅到 #1E88E5. 字不再用 Label, 直接画到分层图上.
        curFont = new Font("Microsoft YaHei", 16F, FontStyle.Regular);
        backTimer = new System.Windows.Forms.Timer();
        backTimer.Interval = 1000;
        backTimer.Tick += delegate { backTimer.Stop(); SetNormal(); };
        // 进度条: 每 16 毫秒走一格, 约 60 帧, 125 格走完 2 秒.
        // 注意: 进度条这里只加数, 不调 UpdateLayered(), 重画只让 animTimer 一家调.
        // 以前进度条和动画两个 Timer 都调 UpdateLayered(), 读卡中每 16 毫秒要重画两张整图,
        // 每张都要新建 Bitmap + GetHbitmap + UpdateLayeredWindow, UI 线程忙不过来, 帧率就掉下来了.
        progressTimer = new System.Windows.Forms.Timer();
        progressTimer.Interval = 16;
        progressTimer.Tick += delegate
        {
            readProgress += 0.008F;
            if (readProgress >= 1F) { readProgress = 1F; progressTimer.Stop(); }
        };
        // 回弹: 每 16 毫秒走一步, 约 60 帧. 松手后 1-3 步弹到 102% (147x57), 4-6 步缩回 144x56.
        reboundTimer = new System.Windows.Forms.Timer();
        reboundTimer.Interval = 16;
        reboundTimer.Tick += delegate
        {
            reboundStep++;
            try
            {
                int cx = Left + Width / 2;
                int cy = Top + Height / 2;
                if (reboundStep == 1) { Width = 139; Height = 54; }
                else if (reboundStep == 2) { Width = 143; Height = 56; }
                else if (reboundStep == 3) { Width = 147; Height = 57; }
                else if (reboundStep == 4) { Width = 146; Height = 57; }
                else if (reboundStep == 5) { Width = 145; Height = 56; }
                else { Width = 144; Height = 56; reboundTimer.Stop(); isShrunk = false; }
                Left = cx - Width / 2; Top = cy - Height / 2;
            }
            catch { }
            // 回弹这里不调 UpdateLayered(), 改宽高会走 OnResize, 那里会调一次, animTimer 每 16 毫秒还会调一次, 调多了帧率掉.
        };
        // 动画: WinForms Timer 每 16 毫秒走一格, 约 60 帧. 平时眨眼、读卡中眼睛左右看、成功蹦、失败摇, 都靠这个数算出来.
        // 帧率修法: 先调 timeBeginPeriod(1), 让 16 毫秒的 Timer 准时走, 不然 Win7 默认 15.6 毫秒一格, 16 毫秒要等 31 毫秒才走一格.
        // 重画只让这一个 Timer 调, 进度条和回弹只改数, 不单独调重画, 不然一格要重画两三次, 帧率反而掉下来.
        // 宠物表情也在这里换: 平时每 2-5 秒随机换一个, 动 3 秒就回平时, 读卡中/成功/失败不抢.
        // 注意: 动画必须在 UI 线程跑, 后台线程抢 Bitmap 会卡死崩溃, 上一版就是这么崩的, 已改回.
        try { timeBeginPeriod(1); } catch { }
        petNextTime = DateTime.Now.AddSeconds(2);
        animTimer = new System.Windows.Forms.Timer();
        animTimer.Interval = 16;
        animTimer.Tick += delegate
        {
            animTick++;
            if (animTick > 10000) animTick = 0;
            try
            {
                if (state == 0)
                {
                    if (petExpr != 0 && DateTime.Now >= petUntil) petExpr = 0;
                    else if (petExpr == 0 && DateTime.Now >= petNextTime)
                    {
                        int[] petList = new int[] { 10, 11, 12, 13, 15 };
                        petExpr = petList[petRand.Next(5)];
                        petUntil = DateTime.Now.AddMilliseconds(3000);
                        petNextTime = petUntil.AddMilliseconds(2000 + petRand.Next(3000));
                    }
                }
                else petExpr = 0;
            }
            catch { }
            UpdateLayered();
        };
        animTimer.Start();
        this.MouseDown += new MouseEventHandler(OnDown);
        this.MouseMove += new MouseEventHandler(OnMove);
        this.MouseUp += new MouseEventHandler(OnUp);
    }

    static GraphicsPath RoundedRect(int x, int y, int w, int h, int r)
    {
        GraphicsPath p = new GraphicsPath();
        p.AddArc(x, y, r * 2, r * 2, 180, 90);
        p.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90);
        p.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90);
        p.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
        p.CloseFigure();
        return p;
    }

    // 6 号磨砂白配色: 白底留着, 只换底色 tint / 边框 / 字. 平时蓝色放浅到 #1E88E5, 揉一点. 小绿点不要了, 团子本身就是状态灯.
    void Palette(out Color bg1, out Color bg2, out Color border, out Color ink)
    {
        if (state == 1) { bg1 = Color.FromArgb(255, 248, 225); bg2 = Color.FromArgb(255, 243, 224); border = Color.FromArgb(255, 183, 77); ink = Color.FromArgb(239, 108, 0); }
        else if (state == 2) { bg1 = Color.FromArgb(232, 245, 233); bg2 = Color.FromArgb(200, 230, 201); border = Color.FromArgb(129, 199, 132); ink = Color.FromArgb(46, 125, 50); }
        else if (state == 3) { bg1 = Color.FromArgb(255, 235, 238); bg2 = Color.FromArgb(255, 205, 210); border = Color.FromArgb(229, 115, 115); ink = Color.FromArgb(198, 40, 40); }
        else if (state == 4) { bg1 = Color.FromArgb(245, 245, 245); bg2 = Color.FromArgb(238, 238, 238); border = Color.FromArgb(189, 189, 189); ink = Color.FromArgb(117, 117, 117); }
        else if (pressed) { bg1 = Color.FromArgb(227, 242, 253); bg2 = Color.FromArgb(187, 222, 251); border = Color.FromArgb(100, 181, 246); ink = Color.FromArgb(21, 101, 192); }
        else { bg1 = Color.White; bg2 = Color.FromArgb(245, 245, 245); border = Color.FromArgb(144, 202, 249); ink = Color.FromArgb(30, 136, 229); }
    }

    // 分层窗口重画: 整张画到 32 位带透明通道的图上, 再 UpdateLayeredWindow 贴到屏幕上.
    // 四个角的像素可以半透明, 所以圆角是平滑的, 没有 Region 的台阶. 每次状态、进度、大小变了都要调一次.
    // 帧率: 图只建一次, 大小变了才重建, 每格只清掉重画, 不然每 16 毫秒新建一张图, GC 忙不过来, 帧率掉下来.
    void UpdateLayered()
    {
        if (!IsHandleCreated) return;
        // 后台线程调这里, 不能直接读 Width/Height/Left/Top (跨线程), 用缓存的字段.
        int w = floatW;
        int h = floatH;
        int l = floatLeft;
        int t = floatTop;
        if (w <= 0 || h <= 0) return;
        // 防重入: 上一格还没画完, 这一格就跳过, 不然两格抢同一张图会卡.
        lock (updateLock)
        {
            if (updating) return;
            updating = true;
        }
        try
        {
            if (layerBmp == null || layerBmp.Width != w || layerBmp.Height != h)
            {
                try { if (layerBmp != null) layerBmp.Dispose(); } catch { }
                layerBmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            }
            Bitmap bmp = layerBmp;
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.Clear(Color.Transparent);
                Color bg1, bg2, border, ink;
                Palette(out bg1, out bg2, out border, out ink);
                // 胶囊: 半径 28, 高 56 的一半, 两头全圆.
                using (GraphicsPath fillPath = RoundedRect(0, 0, w, h, 28))
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, w, h), bg1, bg2, 90F))
                {
                    g.FillPath(b, fillPath);
                }
                // 读卡中进度条: 浅橙从左往右填, 2 秒填满. 先裁成胶囊再画方块, 填出来的边也是圆的.
                if (state == 1 && readProgress > 0F)
                {
                    using (GraphicsPath clipPath = RoundedRect(0, 0, w, h, 28))
                    {
                        g.SetClip(clipPath);
                        using (SolidBrush pb = new SolidBrush(Color.FromArgb(255, 224, 178))) g.FillRectangle(pb, 0, 0, (int)(w * readProgress), h);
                        g.ResetClip();
                    }
                }
                using (GraphicsPath borderPath = RoundedRect(1, 1, w - 2, h - 2, 28))
                using (Pen pen = new Pen(border, 1.5F)) g.DrawPath(pen, borderPath);
                // Grok Bot 圆团子: 正圆 + 两只白眼睛, 颜色跟着状态换, 眼睛形状也跟着换.
                // 团子是形状填色画的, Win7 不用表情字体, 不会变方框. 右边小绿点不要了, 团子本身就是状态灯.
                // 胶囊高 56, 团子半径 14, 中心 (30, 28), 左右留白: 左 16, 右 44, 字 52 开始.
                int blobCx = 30;
                int blobCy = h / 2;
                int blobR = 14;
                int shakeX = 0;
                int floatY = 0;
                int bounceY = 0;
                int eyeOffX = 0;
                int eyeOffY = 0;
                float eyeScale = 1F;
                float blobScaleX = 1F;
                float blobScaleY = 1F;
                float blobRot = 0F;
                // 平时一直在呼吸: 团子 3 秒一胀一缩, 1.0 到 1.03, 轻轻的, 像活着一样.
                float breathe = 1F + 0.03F * (float)Math.Sin(animTick * 0.033);
                if (state == 0)
                {
                    // 平时: 每 2.5 秒眨一下眼 (156 格一个周期, 其中 8 格闭眼), 团子轻轻浮一下 + 呼吸.
                    int cycle = animTick % 156;
                    if (cycle >= 140 && cycle < 148) eyeScale = 0.15F;
                    floatY = (int)(Math.Sin(animTick * 0.04) * 2);
                    blobScaleX = breathe;
                    blobScaleY = breathe;
                    // 宠物表情: 表情和身体一起动, 眼睛在动, 团子身体也跟着动一点. 爱心 14 不要了, 删了.
                    if (petExpr == 10) { eyeOffX = 2; eyeOffY = -2; blobRot = -6F; }
                    else if (petExpr == 11) { floatY = floatY + 2; eyeOffY = 1; }
                    else if (petExpr == 12) { shakeX = (int)(Math.Sin(animTick * 0.5) * 3); }
                    else if (petExpr == 13) { shakeX = (int)(Math.Sin(animTick * 0.05) * 2); eyeScale = 0.4F; }
                    else if (petExpr == 15) { blobScaleX = 1.1F; blobScaleY = 0.9F; }
                }
                else if (state == 1)
                {
                    // 读卡中: 眼睛左右看.
                    eyeOffX = (int)(Math.Sin(animTick * 0.08) * 3);
                }
                else if (state == 2)
                {
                    // 成功: 团子蹦一下, 高度从 5 加到 8, 跳得看得见.
                    bounceY = -(int)(Math.Abs(Math.Sin(animTick * 0.2)) * 8);
                }
                else if (state == 3)
                {
                    // 失败: 团子摇一下头.
                    shakeX = (int)(Math.Sin(animTick * 0.6) * 3);
                }
                blobCx = blobCx + shakeX;
                blobCy = blobCy + floatY + bounceY;
                Color blobColor;
                if (state == 1) blobColor = Color.FromArgb(251, 140, 0);
                else if (state == 2) blobColor = Color.FromArgb(67, 160, 71);
                else if (state == 3) blobColor = Color.FromArgb(229, 57, 53);
                else if (state == 4) blobColor = Color.FromArgb(158, 158, 158);
                else blobColor = Color.FromArgb(30, 136, 229);
                // 团子: 呼吸和果冻挤压用椭圆宽高算, 思考歪头用旋转画.
                int bw = (int)(blobR * 2 * blobScaleX);
                int bh = (int)(blobR * 2 * blobScaleY);
                if (blobRot != 0F)
                {
                    // .NET 4.0 的 Graphics.Restore 必须要传 Save() 回来的状态, 不能空着调, 不然 CS1501.
                    System.Drawing.Drawing2D.GraphicsState gs = g.Save();
                    g.TranslateTransform(blobCx, blobCy);
                    g.RotateTransform(blobRot);
                    g.TranslateTransform(-blobCx, -blobCy);
                    using (SolidBrush bb = new SolidBrush(blobColor)) g.FillEllipse(bb, blobCx - bw / 2, blobCy - bh / 2, bw, bh);
                    g.Restore(gs);
                }
                else
                {
                    using (SolidBrush bb = new SolidBrush(blobColor)) g.FillEllipse(bb, blobCx - bw / 2, blobCy - bh / 2, bw, bh);
                }
                // 眼睛: 白的, 直接画在团子上.
                if (state == 2 || (state == 0 && petExpr == 15))
                {
                    // 成功 / 大笑: 眼睛笑成弯弯, 两条白弧.
                    using (Pen wp = new Pen(Color.White, 2.5F))
                    {
                        wp.StartCap = System.Drawing.Drawing2D.LineCap.Round; wp.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        g.DrawArc(wp, blobCx - 10, blobCy - 5, 8, 8, 180, 180);
                        g.DrawArc(wp, blobCx + 2, blobCy - 5, 8, 8, 180, 180);
                    }
                }
                else if (state == 3)
                {
                    // 失败: 眼睛改成 X, 两只白 X.
                    using (Pen wp = new Pen(Color.White, 2F))
                    {
                        wp.StartCap = System.Drawing.Drawing2D.LineCap.Round; wp.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        g.DrawLine(wp, blobCx - 10, blobCy - 4, blobCx - 4, blobCy + 2);
                        g.DrawLine(wp, blobCx - 4, blobCy - 4, blobCx - 10, blobCy + 2);
                        g.DrawLine(wp, blobCx + 4, blobCy - 4, blobCx + 10, blobCy + 2);
                        g.DrawLine(wp, blobCx + 10, blobCy - 4, blobCx + 4, blobCy + 2);
                    }
                }
                else if (state == 0 && petExpr == 11)
                {
                    // 难过: 眼睛耷拉着, 两条往下斜的白线.
                    using (Pen wp = new Pen(Color.White, 2.5F))
                    {
                        wp.StartCap = System.Drawing.Drawing2D.LineCap.Round; wp.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        g.DrawLine(wp, blobCx - 9, blobCy - 2, blobCx - 3, blobCy + 1);
                        g.DrawLine(wp, blobCx + 3, blobCy + 1, blobCx + 9, blobCy - 2);
                    }
                }
                else if (state == 4)
                {
                    // 没读到: 眼睛平着, 两条白横线.
                    using (SolidBrush wb = new SolidBrush(Color.White))
                    {
                        g.FillRectangle(wb, blobCx - 9, blobCy - 2, 6, 3);
                        g.FillRectangle(wb, blobCx + 3, blobCy - 2, 6, 3);
                    }
                }
                else if (state == 0 && petExpr == 12)
                {
                    // 生气: 眼睛斜下来, 凶凶的.
                    using (Pen wp = new Pen(Color.White, 2.5F))
                    {
                        wp.StartCap = System.Drawing.Drawing2D.LineCap.Round; wp.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        g.DrawLine(wp, blobCx - 9, blobCy - 4, blobCx - 3, blobCy - 1);
                        g.DrawLine(wp, blobCx + 9, blobCy - 4, blobCx + 3, blobCy - 1);
                    }
                }
                else if (state == 0 && petExpr == 13)
                {
                    // 无聊: 眼睛半闭着, 两条白横线.
                    using (SolidBrush wb = new SolidBrush(Color.White))
                    {
                        g.FillRectangle(wb, blobCx - 9, blobCy - 1, 6, 3);
                        g.FillRectangle(wb, blobCx + 3, blobCy - 1, 6, 3);
                    }
                }
                else
                {
                    // 平时 / 读卡中 / 思考: 两只竖白椭圆, 眨眼时压扁, 读卡中左右看, 思考往上看.
                    float eyeH = 9F * eyeScale;
                    float eyeY = blobCy - 1 + eyeOffY - eyeH / 2F;
                    using (SolidBrush wb = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(wb, blobCx - 5 - 3 + eyeOffX, eyeY, 6, eyeH);
                        g.FillEllipse(wb, blobCx + 5 - 3 + eyeOffX, eyeY, 6, eyeH);
                    }
                }
                // 团子外面的小东西: 跟着表情换, 都是形状画的, 不是 emoji, Win7 能显示.
                // 位置在团子右上方 (40, 8), 胶囊 144x56 里, 不出窗口. 动的时候上下浮一下, 高帧率.
                int propX = blobCx + 10;
                int propY = blobCy - 20 + (int)(Math.Sin(animTick * 0.1) * 1.5);
                if (state == 0 && petExpr == 10)
                {
                    // 思考: 黄问号, 黄圆 + 白边 + 白问号 (ASCII, 雅黑里有).
                    using (SolidBrush yb = new SolidBrush(Color.FromArgb(255, 193, 7)))
                    using (Pen wp = new Pen(Color.White, 1.5F))
                    using (SolidBrush tb2 = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(yb, propX - 8, propY - 8, 16, 16);
                        g.DrawEllipse(wp, propX - 8, propY - 8, 16, 16);
                        using (Font qf = new Font("Microsoft YaHei", 10F, FontStyle.Regular))
                        {
                            StringFormat qsf = new StringFormat();
                            qsf.Alignment = StringAlignment.Center; qsf.LineAlignment = StringAlignment.Center;
                            g.DrawString("?", qf, tb2, new RectangleF(propX - 8, propY - 9, 16, 16), qsf);
                        }
                    }
                }
                else if (state == 0 && petExpr == 11)
                {
                    // 难过: 蓝水滴, 往下掉一点, 圆 + 三角画的.
                    int dropY = propY + (int)(Math.Abs(Math.Sin(animTick * 0.08)) * 3);
                    using (SolidBrush db = new SolidBrush(Color.FromArgb(100, 181, 246)))
                    {
                        g.FillEllipse(db, propX - 4, dropY - 4, 8, 8);
                        Point[] tp = new Point[] { new Point(propX - 4, dropY - 2), new Point(propX + 4, dropY - 2), new Point(propX, dropY - 9) };
                        g.FillPolygon(db, tp);
                    }
                }
                else if (state == 0 && petExpr == 12)
                {
                    // 生气: 红感叹号 !!!, ASCII.
                    using (SolidBrush rb = new SolidBrush(Color.FromArgb(229, 57, 53)))
                    using (Font ef = new Font("Microsoft YaHei", 9F, FontStyle.Regular))
                    {
                        g.DrawString("!!!", ef, rb, new RectangleF(propX - 10, propY - 9, 24, 16));
                    }
                }
                else if (state == 0 && petExpr == 13)
                {
                    // 无聊: 灰 Z z, 往上飘, ASCII.
                    using (SolidBrush zb = new SolidBrush(Color.FromArgb(158, 158, 158)))
                    using (Font zf = new Font("Microsoft YaHei", 9F, FontStyle.Regular))
                    {
                        g.DrawString("Z z", zf, zb, new RectangleF(propX - 8, propY - 9, 24, 16));
                    }
                }
                else if (state == 0 && petExpr == 15)
                {
                    // 大笑: 橙音符, 圆 + 竖线 + 横线画的.
                    using (SolidBrush ob = new SolidBrush(Color.FromArgb(255, 140, 0)))
                    using (Pen op = new Pen(Color.FromArgb(255, 140, 0), 1.8F))
                    {
                        g.FillEllipse(ob, propX - 3, propY + 2, 6, 5);
                        g.DrawLine(op, propX + 3, propY + 4, propX + 3, propY - 7);
                        g.DrawLine(op, propX + 3, propY - 7, propX + 8, propY - 5);
                    }
                }
                else if (state == 1)
                {
                    // 读卡中: 放大镜, 圆 + 柄画的.
                    using (Pen mp = new Pen(Color.FromArgb(239, 108, 0), 1.8F))
                    {
                        g.DrawEllipse(mp, propX - 6, propY - 8, 11, 11);
                        g.DrawLine(mp, propX + 4, propY + 2, propX + 8, propY + 6);
                    }
                }
                else if (state == 2)
                {
                    // 已发送: 绿对勾圆, 绿圆 + 白对勾两条线.
                    using (SolidBrush gb = new SolidBrush(Color.FromArgb(67, 160, 71)))
                    using (Pen wp = new Pen(Color.White, 1.5F))
                    using (Pen cp = new Pen(Color.White, 2F))
                    {
                        g.FillEllipse(gb, propX - 8, propY - 8, 16, 16);
                        g.DrawEllipse(wp, propX - 8, propY - 8, 16, 16);
                        cp.StartCap = System.Drawing.Drawing2D.LineCap.Round; cp.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        g.DrawLine(cp, propX - 5, propY, propX - 1, propY + 4);
                        g.DrawLine(cp, propX - 1, propY + 4, propX + 6, propY - 4);
                    }
                }
                else if (state == 3)
                {
                    // 失败: 红叉圆, 红圆 + 白叉两条线.
                    using (SolidBrush rb = new SolidBrush(Color.FromArgb(229, 57, 53)))
                    using (Pen wp = new Pen(Color.White, 1.5F))
                    using (Pen xp = new Pen(Color.White, 2F))
                    {
                        g.FillEllipse(rb, propX - 8, propY - 8, 16, 16);
                        g.DrawEllipse(wp, propX - 8, propY - 8, 16, 16);
                        xp.StartCap = System.Drawing.Drawing2D.LineCap.Round; xp.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        g.DrawLine(xp, propX - 4, propY - 4, propX + 4, propY + 4);
                        g.DrawLine(xp, propX + 4, propY - 4, propX - 4, propY + 4);
                    }
                }
                else if (state == 4)
                {
                    // 未识别: 灰问号, 灰圆 + 白边 + 白问号.
                    using (SolidBrush gb = new SolidBrush(Color.FromArgb(158, 158, 158)))
                    using (Pen wp = new Pen(Color.White, 1.5F))
                    using (SolidBrush tb2 = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(gb, propX - 8, propY - 8, 16, 16);
                        g.DrawEllipse(wp, propX - 8, propY - 8, 16, 16);
                        using (Font qf = new Font("Microsoft YaHei", 10F, FontStyle.Regular))
                        {
                            StringFormat qsf = new StringFormat();
                            qsf.Alignment = StringAlignment.Center; qsf.LineAlignment = StringAlignment.Center;
                            g.DrawString("?", qf, tb2, new RectangleF(propX - 8, propY - 9, 16, 16), qsf);
                        }
                    }
                }
                // 字直接画到图上: 不加粗, 52 开始 (团子 16-44, 留 8 空), 一行, 垂直居中. 右边只留 10 空, 小绿点不要了.
                using (SolidBrush tb = new SolidBrush(ink))
                {
                    StringFormat sf = new StringFormat();
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Alignment = StringAlignment.Near;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    sf.Trimming = StringTrimming.None;
                    RectangleF rect = new RectangleF(52, 0, w - 52 - 10, h);
                    g.DrawString(curText, curFont, tb, rect, sf);
                }
            }
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr oldBitmap = SelectObject(memDc, hBitmap);
            try
            {
                POINT pptDst = new POINT(l, t);
                SIZE psize = new SIZE(w, h);
                POINT pptSrc = new POINT(0, 0);
                BLENDFUNCTION blend = new BLENDFUNCTION();
                blend.BlendOp = 0;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = 1;
                UpdateLayeredWindow(Handle, screenDc, ref pptDst, ref psize, memDc, ref pptSrc, 0, ref blend, 2);
            }
            finally
            {
                SelectObject(memDc, oldBitmap);
                DeleteObject(hBitmap);
                DeleteDC(memDc);
                ReleaseDC(IntPtr.Zero, screenDc);
                // 图是复用的, 这里不 Dispose, 关窗口时才 Dispose.
            }
        }
        catch { }
        finally { try { lock (updateLock) { updating = false; } } catch { } }
    }    // 分层窗口不走普通 OnPaint, 画了也看不见, 直接空着, 不然会闪一下白底.
    protected override void OnPaint(PaintEventArgs e) { }
    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        TopMost = true;
        UpdateLayered();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        TopMost = true;
        UpdateLayered();
    }

    // 隐藏再显示时 Shown 不会再触发, 靠 VisibleChanged 补一次重画, 不然再显示出来会是空的.
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible) { TopMost = true; UpdateLayered(); }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        try { floatW = Width; floatH = Height; floatLeft = Left; floatTop = Top; } catch { }
        UpdateLayered();
    }

    protected override void OnMove(EventArgs e)
    {
        base.OnMove(e);
        try { floatLeft = Left; floatTop = Top; } catch { }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        try { if (animTimer != null) animTimer.Stop(); } catch { }
        try { if (progressTimer != null) progressTimer.Stop(); } catch { }
        try { if (reboundTimer != null) reboundTimer.Stop(); } catch { }
        try { if (layerBmp != null) layerBmp.Dispose(); } catch { }
        try { timeEndPeriod(1); } catch { }
        base.OnFormClosing(e);
    }

    void SetState(int s, string text)
    {
        if (InvokeRequired) { Invoke(new Action<int, string>(SetState), s, text); return; }
        state = s;
        curText = text;
        animTick = 0;
        petExpr = 0;
        if (s == 0) petNextTime = DateTime.Now.AddSeconds(2);
        // 字体揉一点: 全部不加粗, Regular. 字不加粗反而窄一点, 一行更放得下.
        if (s == 4)
        {
            curFont = new Font("Microsoft YaHei", 13F, FontStyle.Regular);
            if (progressTimer != null) progressTimer.Stop();
            readProgress = 0F;
            backTimer.Interval = 2000;
            backTimer.Stop(); backTimer.Start();
        }
        else if (s == 1)
        {
            curFont = new Font("Microsoft YaHei", 13F, FontStyle.Regular);
            readProgress = 0F;
            if (progressTimer != null) progressTimer.Start();
            backTimer.Stop();
        }
        else if (s == 2)
        {
            curFont = new Font("Microsoft YaHei", 15F, FontStyle.Regular);
            if (progressTimer != null) progressTimer.Stop();
            readProgress = 0F;
            backTimer.Interval = 1000; backTimer.Stop(); backTimer.Start();
        }
        else
        {
            curFont = new Font("Microsoft YaHei", 16F, FontStyle.Regular);
            if (progressTimer != null) progressTimer.Stop();
            readProgress = 0F;
            if (s == 3) { backTimer.Interval = 1000; backTimer.Stop(); backTimer.Start(); }
            else { backTimer.Stop(); }
        }
        UpdateLayered();
    }

    public void SetSending() { SetState(1, "读卡中…"); }
    public void SetSuccess() { SetState(2, "已发送"); }
    public void SetFailed() { SetState(3, "失败"); }
    public void SetNoCard() { SetState(4, "未识别"); }
    public void SetNormal() { SetState(0, "读卡"); }

    void OnDown(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        dragging = true;
        moved = false;
        pressed = true;
        // 按下去回弹: 先缩到 95% (137x53), 中心不动, 松手再弹回来.
        try
        {
            if (reboundTimer != null) reboundTimer.Stop();
            if (!isShrunk)
            {
                int cx = Left + Width / 2;
                int cy = Top + Height / 2;
                Width = 137; Height = 53;
                Left = cx - Width / 2; Top = cy - Height / 2;
                isShrunk = true;
            }
        }
        catch { }
        downMouse = Cursor.Position;
        downForm = new Point(Left, Top);
        UpdateLayered();
    }

    void OnMove(object sender, MouseEventArgs e)
    {
        if (!dragging) return;
        Point cur = Cursor.Position;
        int dx = cur.X - downMouse.X;
        int dy = cur.Y - downMouse.Y;
        if (Math.Abs(dx) > 5 || Math.Abs(dy) > 5) moved = true;
        if (moved) { Left = downForm.X + dx; Top = downForm.Y + dy; }
    }

    void OnUp(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            dragging = false;
            pressed = false;
            // 右键改成弹剪贴板窗口 (2026-12-06), 不再隐藏悬浮窗, 也不再弹固定人员窗口.
            // 隐藏悬浮窗改到固定人员窗口里的“隐藏悬浮窗”按钮.
            try
            {
                if (reboundTimer != null) reboundTimer.Stop();
                if (isShrunk)
                {
                    int cx = Left + Width / 2;
                    int cy = Top + Height / 2;
                    Width = 144; Height = 56;
                    Left = cx - Width / 2; Top = cy - Height / 2;
                    isShrunk = false;
                }
            }
            catch { }
            UpdateLayered();
            try { main.ShowClipboard(); } catch { }
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        dragging = false;
        pressed = false;
        // 松手回弹: 从第 0 步开始, 每 16 毫秒走一步, 6 步弹回 144x60.
        try
        {
            if (isShrunk)
            {
                reboundStep = 0;
                if (reboundTimer != null) reboundTimer.Start();
            }
        }
        catch { }
        UpdateLayered();
        if (moved) return;
        try { main.ManualSend(); } catch { }
    }
}

// 固定人员窗口 (2026-12-06 带照片版): 悬浮窗右键弹出, 列出 persons.txt 里的人, 点一个就发一个.
// 存过照片的人按钮上标“有照片”, 发过去跟正常读卡一样; 没存过照片的空着发.
// 窗口里的“＋ 把刚读的证存为固定人员”: 先手动读一次这人的证, 再点它, 就把照片存下来了.
// 窗口本身是普通 WinForms 窗口, 可以拖动、关闭; “隐藏悬浮窗”按钮接替了原来右键隐藏的功能.
public class FixedPersonForm : Form
{
    BridgeForm9526 main;
    Label lblResult;
    FlowLayoutPanel panel;

    public FixedPersonForm(BridgeForm9526 owner)
    {
        main = owner;
        Text = "固定人员";
        Size = new Size(320, 360);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        panel = new FlowLayoutPanel();
        panel.Dock = DockStyle.Fill;
        panel.FlowDirection = FlowDirection.TopDown;
        panel.WrapContents = false;
        panel.AutoScroll = true;
        panel.Padding = new Padding(10);
        Controls.Add(panel);
        LoadPersons();
    }

    void LoadPersons()
    {
        panel.Controls.Clear();
        System.Collections.Generic.List<CardScanSender.Guest> list = main.LoadFixedPersons();
        if (list.Count == 0)
        {
            Label hint = new Label();
            hint.Text = "persons.txt 里还没有人。\r\n一行一个人, 简化格式:\r\n姓名|身份证号|性别|生日YYYYMMDD|住址|民族代码";
            hint.AutoSize = true;
            hint.ForeColor = Color.Gray;
            panel.Controls.Add(hint);
        }
        foreach (CardScanSender.Guest g in list)
        {
            CardScanSender.Guest gg = g;
            string tail = gg.IdCode != null && gg.IdCode.Length >= 4 ? gg.IdCode.Substring(gg.IdCode.Length - 4) : "";
            Button b = new Button();
            b.Text = gg.Name + " ****" + tail + (string.IsNullOrEmpty(gg.PhotoBase64) ? "" : " (有照片)");
            b.Width = 280; b.Height = 36;
            b.Click += delegate { main.SendFixedPerson(gg); };
            panel.Controls.Add(b);
        }
        lblResult = new Label();
        lblResult.Text = "点一个人就发一次, 不读卡。标“有照片”的跟正常读卡一样发。";
        lblResult.AutoSize = true;
        lblResult.ForeColor = Color.Gray;
        panel.Controls.Add(lblResult);
        Button btnSaveFixed = new Button();
        btnSaveFixed.Text = "＋ 把刚读的证存为固定人员";
        btnSaveFixed.Width = 280; btnSaveFixed.Height = 32;
        btnSaveFixed.Click += delegate { main.SaveLastCardAsFixedPerson(); LoadPersons(); };
        panel.Controls.Add(btnSaveFixed);
        Button btnHide = new Button();
        btnHide.Text = "隐藏悬浮窗";
        btnHide.Width = 280; btnHide.Height = 32;
        btnHide.Click += delegate { try { main.HideFloat(); } catch { } };
        panel.Controls.Add(btnHide);
        Button btnClose = new Button();
        btnClose.Text = "关闭";
        btnClose.Width = 280; btnClose.Height = 32;
        btnClose.Click += delegate { Close(); };
        panel.Controls.Add(btnClose);
    }

    public void SetResult(string s)
    {
        if (InvokeRequired) { Invoke(new Action(delegate { SetResult(s); })); return; }
        if (lblResult != null) lblResult.Text = s;
    }
}

// 剪贴板窗口 (2026-12-06 单窗口版): 只有一个窗口, 不是两个.
// 右键悬浮窗弹出它, 320x240; 点“领导”同一个窗口变成 520x300 的领导页,
// 点左上角“← 返回”变回剪贴板, 点右上角 X 直接关.
// 不用 Windows 原生框: FormBorderStyle.None, 自己画紫色顶栏, 顶栏可拖.
// 剪贴板上没有隐藏悬浮窗按钮. 窗口里没有说明文字.
// 领导页: 左边人名按姓名拼音首字母 A-Z 排, 可搜, 可上下滑, + 添加;
// 右边 4 行只显示信息本身, 没有“姓名:”这类前缀, 点哪行就只复制那行的信息.
public class ClipboardWindowForm : Form
{
    BridgeForm9526 main;
    Panel header;
    Label lblHeaderTitle;
    Button btnBack, btnClose;
    Panel pnlClipboard, pnlLeaders;
    TextBox txt;
    ListBox lst;
    TextBox txtSearch;
    Label lblTitle;
    Button btnName, btnId, btnAddr, btnBirth;
    System.Collections.Generic.List<BridgeForm9526.LeaderInfo> all;
    Point dragOffset;
    bool dragging;
    Point lastFloatPos;
    FloatBallForm floatFormRef;
    bool suppressFollow;

    public ClipboardWindowForm(BridgeForm9526 owner)
    {
        main = owner;
        Text = "剪贴板";
        Size = new Size(320, 240);
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true;
        BackColor = Color.White;

        header = new Panel();
        header.Height = 32; header.Left = 0; header.Top = 0; header.Width = 320;
        header.BackColor = Color.FromArgb(123, 94, 167);
        Controls.Add(header);
        btnBack = new Button();
        btnBack.Text = "← 返回"; btnBack.ForeColor = Color.White; btnBack.BackColor = Color.FromArgb(123, 94, 167);
        btnBack.FlatStyle = FlatStyle.Flat; btnBack.FlatAppearance.BorderSize = 0;
        btnBack.Width = 62; btnBack.Height = 32; btnBack.Left = 0; btnBack.Top = 0; btnBack.Visible = false;
        btnBack.Click += delegate { ShowClipboardView(); };
        header.Controls.Add(btnBack);
        lblHeaderTitle = new Label();
        lblHeaderTitle.Text = "剪贴板"; lblHeaderTitle.ForeColor = Color.White;
        lblHeaderTitle.AutoSize = true; lblHeaderTitle.Left = 70; lblHeaderTitle.Top = 8;
        header.Controls.Add(lblHeaderTitle);
        btnClose = new Button();
        btnClose.Text = "✕"; btnClose.ForeColor = Color.White; btnClose.BackColor = Color.FromArgb(123, 94, 167);
        btnClose.FlatStyle = FlatStyle.Flat; btnClose.FlatAppearance.BorderSize = 0;
        btnClose.Width = 40; btnClose.Height = 32; btnClose.Top = 0;
        btnClose.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnClose.Left = Width - 40;
        btnClose.Click += delegate { Close(); };
        header.Controls.Add(btnClose);
        header.MouseDown += delegate(object s, MouseEventArgs e) { dragging = true; dragOffset = new Point(e.X, e.Y); };
        header.MouseMove += delegate(object s, MouseEventArgs e)
        {
            if (!dragging) return;
            int dx = e.X - dragOffset.X;
            int dy = e.Y - dragOffset.Y;
            if (dx == 0 && dy == 0) return;
            Location = new Point(Left + dx, Top + dy);
            // 双向跟随: 拖剪贴板, 悬浮窗也跟着动一样的距离, 两个永远贴在一起, 不会分开.
            // 悬浮窗动的时候会触发 OnFloatMoved, 用 suppressFollow 拦一下, 免得再推剪贴板一次.
            try
            {
                suppressFollow = true;
                main.MoveFloatBy(dx, dy);
                lastFloatPos = main.GetFloatLocation();
            }
            finally { suppressFollow = false; }
        };
        header.MouseUp += delegate { dragging = false; };

        pnlClipboard = new Panel();
        pnlClipboard.Left = 0; pnlClipboard.Top = 32; pnlClipboard.Width = 320; pnlClipboard.Height = 208;
        Controls.Add(pnlClipboard);
        txt = new TextBox();
        txt.Multiline = true; txt.ScrollBars = ScrollBars.Vertical;
        txt.Left = 0; txt.Top = 0; txt.Width = 320; txt.Height = 166; txt.Font = new Font("微软雅黑", 10F);
        txt.Text = main.LoadClipboardText();
        pnlClipboard.Controls.Add(txt);
        Panel bottom = new Panel();
        bottom.Height = 42; bottom.Left = 0; bottom.Top = 166; bottom.Width = 320;
        pnlClipboard.Controls.Add(bottom);
        Button btnCopy = new Button();
        btnCopy.Text = "复制"; btnCopy.Width = 90; btnCopy.Height = 32; btnCopy.Left = 10; btnCopy.Top = 5;
        btnCopy.BackColor = Color.FromArgb(123, 94, 167); btnCopy.ForeColor = Color.White;
        btnCopy.Click += delegate { try { if (txt.Text.Length > 0) Clipboard.SetText(txt.Text); } catch { } };
        bottom.Controls.Add(btnCopy);
        Button btnClear = new Button();
        btnClear.Text = "清空"; btnClear.Width = 90; btnClear.Height = 32; btnClear.Left = 110; btnClear.Top = 5;
        btnClear.Click += delegate { txt.Text = ""; };
        bottom.Controls.Add(btnClear);
        Button btnLeader = new Button();
        btnLeader.Text = "领导"; btnLeader.Width = 90; btnLeader.Height = 32; btnLeader.Left = 210; btnLeader.Top = 5;
        btnLeader.BackColor = Color.FromArgb(230, 81, 0); btnLeader.ForeColor = Color.White;
        btnLeader.Click += delegate { ShowLeadersView(); };
        bottom.Controls.Add(btnLeader);

        pnlLeaders = new Panel();
        pnlLeaders.Left = 0; pnlLeaders.Top = 32; pnlLeaders.Width = 344; pnlLeaders.Height = 208; pnlLeaders.Visible = false;
        Controls.Add(pnlLeaders);
        // 领导页不用 Dock 排版, 全部用绝对坐标, 免得左右两栏互相盖住.
        // 窗口 514x240, 顶栏 32, 领导区高 208.
        // 左栏 x 6-144, 右边 4 个框 x 162-502, 右边距 12, 跟窗口右边框对齐.
        txtSearch = new TextBox();
        txtSearch.Left = 6; txtSearch.Top = 6; txtSearch.Width = 138; txtSearch.Height = 24;
        txtSearch.TextChanged += delegate { RefreshList(); };
        pnlLeaders.Controls.Add(txtSearch);
        lst = new ListBox();
        lst.Left = 6; lst.Top = 36; lst.Width = 138; lst.Height = 130;
        lst.SelectedIndexChanged += delegate { ShowSelected(); };
        pnlLeaders.Controls.Add(lst);
        Button btnAdd = new Button();
        btnAdd.Text = "+ 添加"; btnAdd.Left = 6; btnAdd.Top = 172; btnAdd.Width = 66; btnAdd.Height = 30;
        btnAdd.Click += delegate
        {
            AddLeaderForm f = new AddLeaderForm(main);
            if (f.ShowDialog(this) == DialogResult.OK) LoadLeaders(f.SavedName);
        };
        pnlLeaders.Controls.Add(btnAdd);
        Button btnDel = new Button();
        btnDel.Text = "删除"; btnDel.Left = 78; btnDel.Top = 172; btnDel.Width = 66; btnDel.Height = 30;
        btnDel.Click += delegate
        {
            try
            {
                if (lst.SelectedIndex < 0) return;
                string name = lst.SelectedItem.ToString();
                main.DeleteLeader(name);
                LoadLeaders(null);
            }
            catch { }
        };
        pnlLeaders.Controls.Add(btnDel);
        lblTitle = new Label();
        lblTitle.AutoSize = true; lblTitle.Font = new Font("微软雅黑", 11F, FontStyle.Bold);
        lblTitle.Left = 162; lblTitle.Top = 8;
        pnlLeaders.Controls.Add(lblTitle);
        btnName = MkField(40);
        btnId = MkField(82);
        btnAddr = MkField(124);
        btnBirth = MkField(166);
        // 跟随悬浮窗: 不用定时器轮询 (200 毫秒一跳, 一卡一卡还慢半拍),
        // 直接挂悬浮窗的 LocationChanged 事件, 它一动就马上跟着动, 不卡不慢.
        lastFloatPos = main.GetFloatLocation();
        try
        {
            floatFormRef = main.GetFloatForm();
            if (floatFormRef != null) floatFormRef.LocationChanged += OnFloatMoved;
        }
        catch { }
    }

    void OnFloatMoved(object sender, EventArgs e)
    {
        try
        {
            if (suppressFollow) { lastFloatPos = main.GetFloatLocation(); return; }
            if (!main.IsFloatVisible()) { lastFloatPos = main.GetFloatLocation(); return; }
            Point now = main.GetFloatLocation();
            if (now.X < -9000) return;
            int dx = now.X - lastFloatPos.X;
            int dy = now.Y - lastFloatPos.Y;
            lastFloatPos = now;
            if (dx != 0 || dy != 0) Location = new Point(Left + dx, Top + dy);
        }
        catch { }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        try { if (floatFormRef != null) floatFormRef.LocationChanged -= OnFloatMoved; } catch { }
        try { main.SaveClipboardText(txt.Text); } catch { }
        base.OnFormClosed(e);
    }

    Button MkField(int top)
    {
        Button b = new Button();
        b.Left = 162; b.Top = top; b.Width = 170; b.Height = 36;
        b.TextAlign = ContentAlignment.MiddleLeft;
        b.FlatStyle = FlatStyle.Flat; b.BackColor = Color.White; b.ForeColor = Color.Black;
        b.Click += delegate
        {
            try { string v = (string)b.Tag; if (!string.IsNullOrEmpty(v)) Clipboard.SetText(v); } catch { }
        };
        pnlLeaders.Controls.Add(b);
        return b;
    }

    public void ShowClipboardView()
    {
        pnlLeaders.Visible = false;
        pnlClipboard.Visible = true;
        Size = new Size(320, 240);
        header.Width = 320;
        pnlClipboard.Width = 320; pnlClipboard.Height = 208;
        lblHeaderTitle.Text = "剪贴板";
        lblHeaderTitle.Left = 12;
        btnBack.Visible = false;
        btnClose.Left = Width - 40;
        lastFloatPos = main.GetFloatLocation();
    }

    public void ShowLeadersView()
    {
        pnlClipboard.Visible = false;
        pnlLeaders.Visible = true;
        // 右侧框缩短一半: 340 -> 170, 窗口跟着缩:
        // 左边 150 + 左边距 12 + 框 170 + 右边距 12 = 344, 右边框和信息框的右边缘对齐.
        Size = new Size(344, 240);
        header.Width = 344;
        pnlLeaders.Width = 344; pnlLeaders.Height = 208;
        lblHeaderTitle.Text = "领导";
        lblHeaderTitle.Left = 70;
        btnBack.Visible = true;
        btnClose.Left = Width - 40;
        lastFloatPos = main.GetFloatLocation();
        LoadLeaders(null);
    }

    void LoadLeaders(string selectName)
    {
        all = main.LoadLeaders();
        all.Sort(delegate(BridgeForm9526.LeaderInfo a, BridgeForm9526.LeaderInfo b)
        {
            int c = string.Compare(GetInitial(a.Name), GetInitial(b.Name), StringComparison.Ordinal);
            if (c != 0) return c;
            return string.Compare(a.Name, b.Name, StringComparison.Ordinal);
        });
        if (txtSearch != null) txtSearch.Text = "";
        RefreshList();
        if (selectName != null && selectName.Length > 0)
        {
            for (int i = 0; i < lst.Items.Count; i++)
                if (lst.Items[i].ToString() == selectName) { lst.SelectedIndex = i; break; }
        }
        else if (lst.Items.Count > 0) lst.SelectedIndex = 0;
        ShowSelected();
    }

    void RefreshList()
    {
        if (lst == null || all == null) return;
        string q = txtSearch != null ? txtSearch.Text.Trim() : "";
        lst.Items.Clear();
        foreach (BridgeForm9526.LeaderInfo li in all)
        {
            if (q.Length > 0 && li.Name.IndexOf(q) < 0 && GetInitial(li.Name) != q.ToUpper()) continue;
            lst.Items.Add(li.Name);
        }
        if (lst.Items.Count > 0) lst.SelectedIndex = 0;
    }

    void ShowSelected()
    {
        if (lst == null || all == null || lst.SelectedIndex < 0 || lst.SelectedIndex >= lst.Items.Count) return;
        string name = lst.SelectedItem.ToString();
        BridgeForm9526.LeaderInfo found = null;
        foreach (BridgeForm9526.LeaderInfo li in all) if (li.Name == name) { found = li; break; }
        if (found == null) return;
        lblTitle.Text = found.Name;
        SetField(btnName, found.Name);
        SetField(btnId, found.IdCode);
        SetField(btnAddr, found.Address);
        SetField(btnBirth, found.Birth);
    }

    void SetField(Button b, string v)
    {
        b.Tag = v;
        b.Text = v;
    }

    static string GetInitial(string name)
    {
        if (string.IsNullOrEmpty(name)) return "#";
        char c = name[0];
        if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')) return char.ToUpper(c).ToString();
        try
        {
            byte[] bytes = Encoding.GetEncoding("GB2312").GetBytes(name.Substring(0, 1));
            if (bytes.Length < 2) return "#";
            int code = bytes[0] * 256 + bytes[1] - 65536;
            if (code >= 45217 && code <= 45252) return "A";
            if (code >= 45253 && code <= 45760) return "B";
            if (code >= 45761 && code <= 46317) return "C";
            if (code >= 46318 && code <= 46825) return "D";
            if (code >= 46826 && code <= 47009) return "E";
            if (code >= 47010 && code <= 47296) return "F";
            if (code >= 47297 && code <= 47613) return "G";
            if (code >= 47614 && code <= 48118) return "H";
            if (code >= 48119 && code <= 49061) return "J";
            if (code >= 49062 && code <= 49323) return "K";
            if (code >= 49324 && code <= 49895) return "L";
            if (code >= 49896 && code <= 50370) return "M";
            if (code >= 50371 && code <= 50613) return "N";
            if (code >= 50614 && code <= 50621) return "O";
            if (code >= 50622 && code <= 50905) return "P";
            if (code >= 50906 && code <= 51386) return "Q";
            if (code >= 51387 && code <= 51445) return "R";
            if (code >= 51446 && code <= 52217) return "S";
            if (code >= 52218 && code <= 52697) return "T";
            if (code >= 52698 && code <= 52979) return "W";
            if (code >= 52980 && code <= 53640) return "X";
            if (code >= 53641 && code <= 54480) return "Y";
            if (code >= 54481 && code <= 55289) return "Z";
        }
        catch { }
        return "#";
    }
}

// 添加领导: 4 个格子分开填, 姓名、身份证号、地址、出生年月(1990-09-06)
// 也是无原生框, 紫色顶栏, 可拖动.
public class AddLeaderForm : Form
{
    BridgeForm9526 main;
    TextBox tName, tId, tAddr, tBirth;
    public string SavedName = "";
    Point dragOffset;
    bool dragging;

    public AddLeaderForm(BridgeForm9526 owner)
    {
        main = owner;
        Text = "添加";
        Size = new Size(320, 280);
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;
        Panel header = new Panel();
        header.Height = 32; header.Dock = DockStyle.Top;
        header.BackColor = Color.FromArgb(123, 94, 167);
        Controls.Add(header);
        Label title = new Label();
        title.Text = "添加"; title.ForeColor = Color.White; title.AutoSize = true; title.Left = 12; title.Top = 8;
        header.Controls.Add(title);
        Button btnX = new Button();
        btnX.Text = "✕"; btnX.ForeColor = Color.White; btnX.BackColor = Color.FromArgb(123, 94, 167);
        btnX.FlatStyle = FlatStyle.Flat; btnX.FlatAppearance.BorderSize = 0;
        btnX.Width = 40; btnX.Height = 32; btnX.Left = 280; btnX.Top = 0;
        btnX.Click += delegate { Close(); };
        header.Controls.Add(btnX);
        header.MouseDown += delegate(object s, MouseEventArgs e) { dragging = true; dragOffset = new Point(e.X, e.Y); };
        header.MouseMove += delegate(object s, MouseEventArgs e) { if (dragging) { Location = new Point(Left + e.X - dragOffset.X, Top + e.Y - dragOffset.Y); } };
        header.MouseUp += delegate { dragging = false; };
        tName = AddRow("姓名", 48);
        tId = AddRow("身份证号", 88);
        tAddr = AddRow("地址", 128);
        tBirth = AddRow("出生年月", 168);
        Button btnOk = new Button();
        btnOk.Text = "保存"; btnOk.Width = 80; btnOk.Height = 32; btnOk.Left = 60; btnOk.Top = 220;
        btnOk.Click += delegate
        {
            if (tName.Text.Trim().Length == 0 || tId.Text.Trim().Length == 0)
            { MessageBox.Show("姓名和身份证号要填。", "提示"); return; }
            BridgeForm9526.LeaderInfo li = new BridgeForm9526.LeaderInfo();
            li.Name = tName.Text.Trim(); li.IdCode = tId.Text.Trim(); li.Address = tAddr.Text.Trim(); li.Birth = tBirth.Text.Trim();
            main.SaveLeader(li);
            SavedName = li.Name;
            DialogResult = DialogResult.OK;
            Close();
        };
        Controls.Add(btnOk);
        Button btnCancel = new Button();
        btnCancel.Text = "取消"; btnCancel.Width = 80; btnCancel.Height = 32; btnCancel.Left = 160; btnCancel.Top = 220;
        btnCancel.Click += delegate { Close(); };
        Controls.Add(btnCancel);
    }

    TextBox AddRow(string label, int top)
    {
        Label l = new Label();
        l.Text = label; l.AutoSize = true; l.Left = 12; l.Top = top + 4;
        Controls.Add(l);
        TextBox t = new TextBox();
        t.Left = 90; t.Top = top; t.Width = 200;
        Controls.Add(t);
        return t;
    }
}
