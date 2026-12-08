// 精伦 iDR210 读卡（C#，.NET Framework 4.0，32 位）
// DLL：sdtapi.dll，位置在 C:\用户\公用\公用文档\CloudPMS\scan\
//     把 sdtapi.dll 和 SavePhoto.dll 都复制到桥程序的同一个文件夹里。
//     SavePhoto.dll 是照片转换用的，sdtapi.dll 会自己去找它，
//     找不到它照片就出不来，文字字段还能出。
// 函数签名来自 sdtapi.h。
//
// 关键修正（2026-11-29 诊断结果）：
//   SDT_StartFindIDCard 成功时返回 0x9F，不是 0x90；
//   SDT_SelectIDCard 成功时返回 0x90；
//   InitComm / ReadBaseInfos / ReadBaseInfosPhoto 成功时返回 1，不是 0x90。
//   之前代码只认 0x90，所以证明明找到了也被当成“没找到”。
// 照片修正（2026-11-29）：
//   不能先调 ReadBaseInfos 再调 ReadBaseInfosPhoto，
//   证读一次以后第二次就认不到了，得只调一次 ReadBaseInfosPhoto，
//   文字和照片一次都出来。directory 参数要以 \ 结尾，
//   照片文件一般是 zp.bmp，用 System.Drawing 转成 JPG 再发给创世。
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

public static class IdCardReader
{
    const string DLL = "sdtapi.dll";

    [DllImport(DLL, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    static extern int InitComm(int iPort);
    [DllImport(DLL, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    static extern int CloseComm();
    [DllImport(DLL, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    static extern int Authenticate();
    [DllImport(DLL, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    static extern int ReadBaseInfos(
        StringBuilder Name, StringBuilder Gender, StringBuilder Folk,
        StringBuilder BirthDay, StringBuilder Code, StringBuilder Address,
        StringBuilder Agency, StringBuilder ExpireStart, StringBuilder ExpireEnd);
    [DllImport(DLL, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    static extern int ReadBaseInfosPhoto(
        StringBuilder Name, StringBuilder Gender, StringBuilder Folk,
        StringBuilder BirthDay, StringBuilder Code, StringBuilder Address,
        StringBuilder Agency, StringBuilder ExpireStart, StringBuilder ExpireEnd,
        string directory);

    public class Card
    {
        public string Name, Gender, Folk, BirthDay, Code, Address, Agency, ExpireStart, ExpireEnd;
        public string PhotoBase64;
        public string PhotoFile;
    }

    static bool Ok(int rc) { return rc == 1 || rc == 0x90 || rc == 0; }

    static string PhotoToJpgBase64(string file)
    {
        string ext = Path.GetExtension(file).ToLowerInvariant();
        if (ext == ".jpg" || ext == ".jpeg") return Convert.ToBase64String(File.ReadAllBytes(file));
        using (var img = Image.FromFile(file))
        using (var ms = new MemoryStream())
        {
            img.Save(ms, ImageFormat.Jpeg);
            return Convert.ToBase64String(ms.ToArray());
        }
    }

    public static Card Read()
    {
        DateTime readStart = DateTime.Now;
        string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "photo");
        Directory.CreateDirectory(dir);
        string dirSlash = dir.EndsWith("\\") ? dir : dir + "\\";
        // 先清掉上次的照片，免得读到旧的。
        foreach (var f in new DirectoryInfo(dir).GetFiles()) { try { f.Delete(); } catch { } }

        int rc = InitComm(1001);
        if (!Ok(rc)) throw new Exception("InitComm 失败，返回 0x" + rc.ToString("X"));
        try
        {
            Authenticate();
            var name = new StringBuilder(32); var gender = new StringBuilder(4);
            var folk = new StringBuilder(8); var birth = new StringBuilder(16);
            var code = new StringBuilder(40); var addr = new StringBuilder(72);
            var agency = new StringBuilder(32); var expS = new StringBuilder(16); var expE = new StringBuilder(16);
            // 只调一次带照片的版本，文字和照片一次都出来。
            rc = ReadBaseInfosPhoto(name, gender, folk, birth, code, addr, agency, expS, expE, dirSlash);
            if (!Ok(rc) || string.IsNullOrEmpty(code.ToString().Trim()))
                throw new Exception("没找到身份证，先把证放到读卡器上。");
            var card = new Card
            {
                Name = name.ToString().Trim(), Gender = gender.ToString().Trim(),
                Folk = folk.ToString().Trim(), BirthDay = birth.ToString().Trim(),
                Code = code.ToString().Trim(), Address = addr.ToString().Trim(),
                Agency = agency.ToString().Trim(), ExpireStart = expS.ToString().Trim(),
                ExpireEnd = expE.ToString().Trim(),
            };
            // 照片文件：只认本次读卡刚写出的 zp.bmp / zp.jpg，写出时间必须在本次读卡开始之后。
            // 以前是“目录里最新的、5 分钟内的任意 bmp/jpg”，第一个人的旧照片删不掉（被界面锁住）
            // 又在 5 分钟内，下一个人就直接用了第一张照片，名字对、照片错。
            // 现在旧照片一律不用：找不到新照片就 PhotoBase64 留空，不发错照片。
            string photoFile = null;
            foreach (string d in new[] { dir, AppDomain.CurrentDomain.BaseDirectory })
            {
                var files = new DirectoryInfo(d).GetFiles();
                if (files.Length == 0) continue;
                Array.Sort(files, (x, y) => y.LastWriteTime.CompareTo(x.LastWriteTime));
                // 先找 zp.bmp / zp.jpg，再找别的 bmp/jpg。
                foreach (string want in new[] { "zp.bmp", "zp.jpg", "zp.jpeg" })
                {
                    foreach (var f in files)
                    {
                        if (f.Name.ToLowerInvariant() == want && f.LastWriteTime >= readStart.AddSeconds(-2))
                        { photoFile = f.FullName; break; }
                    }
                    if (photoFile != null) break;
                }
                if (photoFile != null) break;
                foreach (var f in files)
                {
                    string e = f.Extension.ToLowerInvariant();
                    if ((e == ".bmp" || e == ".jpg" || e == ".jpeg") && f.LastWriteTime >= readStart.AddSeconds(-2))
                    { photoFile = f.FullName; break; }
                }
                if (photoFile != null) break;
            }
            if (photoFile != null)
            {
                card.PhotoFile = photoFile;
                try { card.PhotoBase64 = PhotoToJpgBase64(photoFile); } catch { }
            }
            return card;
        }
        finally { try { CloseComm(); } catch { } }
    }

    public static CardScanSender.Guest ToGuest(Card c)
    {
        return new CardScanSender.Guest
        {
            Id = c.Code, Name = c.Name,
            Sex = c.Gender == "女" ? "2" : "1",
            Nation = "01",
            Birthday = c.BirthDay, Address = c.Address, IdCode = c.Code,
            Department = c.Agency, StartDate = c.ExpireStart, EndDate = c.ExpireEnd,
            PhotoBase64 = c.PhotoBase64 ?? "",
        };
    }
}
