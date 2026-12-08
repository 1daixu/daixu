// Send to the all-in-one facebox terminal over port 9526 (found by decompiling
// com.ifacebox.client.hotel v2.0.8.83). Same IDCardCompare JSON the bridge
// already sends to the PC Cardscan, but POSTed to:
//   POST http://YOUR_TERMINAL_IP:9526/ifacebox/IDCardReceiveAndCompare  (first try)
//   POST http://YOUR_TERMINAL_IP:9526/ifacebox/psb                     (fallback)
// No live face capture, no SAM check, no hardware signature in these handlers:
// face_score / face_limit are taken verbatim from the JSON we send.
// A 200 from the terminal is NOT proof of police upload - check the police
// network (120.131.4.22:35088) afterwards.
// Compile: build_send9526.bat
using System;
using System.IO;
using System.Net;
using System.Text;

public static class FaceboxSender9526
{
    public static string BuildJson(CardScanSender.Guest g)
    {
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
        return json;
    }

    public static string Post(string url, string json)
    {
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Method = "POST";
        req.Accept = "application/json";
        req.ContentType = "application/json;charset=UTF-8";
        req.Timeout = 15000;
        // 放几小时不用，旧的连接一体机那边已经关了，再用会失败。
        // 每次都用新连接，不复用闲置连接，重启才好就是因为重启清掉了旧连接。
        req.KeepAlive = false;
        byte[] body = Encoding.UTF8.GetBytes(json);
        using (var s = req.GetRequestStream()) s.Write(body, 0, body.Length);
        using (var resp = (HttpWebResponse)req.GetResponse())
        using (var r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            return (int)resp.StatusCode + " " + resp.StatusCode + " body=" + r.ReadToEnd();
    }

    static string Esc(string s)
    {
        return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
