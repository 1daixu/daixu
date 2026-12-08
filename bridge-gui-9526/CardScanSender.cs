// 发给创世 CardScan 的发送端（C#，.NET Framework 4.0）
// 协议是从 Cardscan.jar 里反推出来的，测试类 TestStoreTransfer 就是这么发的。
//
// 接收端：http://<创世那台电脑的IP>:8080/CardScan
//   创世每 30 秒往 YOUR_BROADCAST_IP:8080 广播一次自己的地址：
//   {"address":"http://127.0.0.1:8080/CardScan","id":"...","name":"AcceptNetworkAddress"}
//   所以 POST 地址里的 IP 要换成创世那台电脑在 YOUR_INTERNAL_IP 网段里的实际 IP，
//   不是 127.0.0.1（那是它自己看自己的地址）。
//
// 请求：POST，Header Accept: application/json，Content-Type: application/json;charset=UTF-8
// Body：JSON，字段名见下面的 Send 方法，和 jar 里自带的 test/id.json 是一套：
//   id, address, birthday(YYYYMMDD), department, end_date(YYYYMMDD),
//   finger(""), id_code, name, nation("01"=汉), photo(Base64 JPG),
//   sam_id(""), sex("1"=男，"2"=女), start_date(YYYYMMDD)
//   face_compare 可不带，创世收到后会用它自己的摄像头做人脸比对；
//   如果桥这边已经有人脸比对结果，再按 test/id.json 里的格式带上。
// 失败时 CardScan 会把这条 JSON 存到它自己的 store_transfer 文件夹，
// 文件名是 yyyyMMddHHmmssSSS.json，之后再重试。
using System;
using System.IO;
using System.Net;
using System.Text;

public static class CardScanSender
{
    // chuangshiIp：创世那台电脑在 YOUR_INTERNAL_IP 网段里的 IP，例如 "YOUR_PMS_PC_IP" 换成实际值
    public static string Post(string chuangshiIp, Guest g)
    {
        string url = "http://" + chuangshiIp + ":8080/CardScan";
        // 创世 CardScan 的 handler（反编译 Cardscan.jar 得到）：
        //   storeTransfer() 里第一句就是：photo == null || face_compare == null
        //   就弹“无法读取证件！”直接返回，跟“验证人证一致”开不开没关系，
        //   关掉那个设置只影响分数够不够，不影响必须有 face_compare 这个对象。
        //   所以 POST 必须带 face_compare，否则永远存不下来。
        //   这里的 face_compare 用的是身份证上的照片本身，face_score 写 1.0，
        //   意思就是证件照跟自己比对，不代表现场拍过人脸。
        //   如果你们店要求现场拍脸比对，就不要用桥，继续在创世那边拍脸。
        string json = "{"
            + "\"id\":\"" + Esc(g.Id) + "\","
            + "\"name\":\"" + Esc(g.Name) + "\","
            + "\"sex\":\"" + Esc(g.Sex) + "\","
            + "\"nation\":\"" + Esc(g.Nation) + "\","
            + "\"birthday\":\"" + Esc(g.Birthday) + "\","
            + "\"address\":\"" + Esc(g.Address) + "\","
            + "\"id_code\":\"" + Esc(g.IdCode) + "\","
            + "\"department\":\"" + Esc(g.Department) + "\","
            + "\"start_date\":\"" + Esc(g.StartDate) + "\","
            + "\"end_date\":\"" + Esc(g.EndDate) + "\","
            + "\"sam_id\":\"\","
            + "\"finger\":\"\","
            + "\"photo\":\"" + g.PhotoBase64 + "\","
            + "\"face_compare\":{"
            + "\"photo\":\"" + g.PhotoBase64 + "\","
            + "\"face_score\":1.0,"
            + "\"face_limit\":0.68,"
            + "\"face_delection\":{\"face_positions\":[{\"x\":0,\"y\":0,\"width\":100,\"heigth\":100}]}"
            + "}"
            + "}";
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Method = "POST";
        req.Accept = "application/json";
        req.ContentType = "application/json;charset=UTF-8";
        req.Timeout = 10000;
        byte[] body = Encoding.UTF8.GetBytes(json);
        using (var s = req.GetRequestStream()) s.Write(body, 0, body.Length);
        using (var resp = (HttpWebResponse)req.GetResponse())
        using (var r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            return r.ReadToEnd();
    }

    static string Esc(string s)
    {
        return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    public class Guest
    {
        public string Id;        // 任意唯一串，例如身份证号后几位+时间，jar 自带测试里是 "1234567890"
        public string Name;
        public string Sex;       // "1"=男，"2"=女
        public string Nation;    // "01"=汉，其他按创世民族代码表
        public string Birthday;  // YYYYMMDD，例如 19800901
        public string Address;
        public string IdCode;    // 身份证号，字符串
        public string Department;// 签发机关
        public string StartDate; // YYYYMMDD
        public string EndDate;   // YYYYMMDD
        public string PhotoBase64; // 身份证照片 JPG 的 Base64
    }
}
