using JerryWorkstation.Core;

internal static class Example
{
    public static ProjectPlan Build()
    {
        var a = BuildBoard(
            ("react", "库房浏览器", 42, 125),
            ("iis", "内网站点 01", 310, 125),
            ("aspnet", "内网站点 01", 578, 125),
            ("sqlserver", "数据中心 02", 846, 125));
        var b = BuildBoard(
            ("winui", "仓库扫码工作站", 62, 48),
            ("nginx", "内网代理 03", 356, 48),
            ("aspnet", "应用服务器 04", 356, 243),
            ("sqlserver", "数据中心 02", 624, 243));
        return Studio.New("仓库收货与库存复核") with
        {
            Users = 60, Intranet = true, WindowsServer = true,
            Notes = "库管员在收货区扫码登记，复核员核对异常数量。两种方案均使用既有库存库，要求现场联网。\n"
                  + "方案 A 沿用浏览器与现有 IIS 站点，试点时验证扫码输入和焦点切换。\n"
                  + "方案 B 使用 Windows 专用客户端，接口独立部署。试点时验证扫码设备兼容性和终端升级流程。",
            Design = new(a, b, true)
        };
    }

    private static DesignBoard BuildBoard(params (string Id, string Location, double X, double Y)[] path)
    {
        var board = DesignBoard.Empty;
        string? previous = null;
        foreach (var (id, location, x, y) in path)
        {
            board = Studio.Add(board, id);
            board = Studio.Assign(board, id, location);
            board = Studio.Move(board, id, x, y);
            if (previous != null)
                board = Studio.Connect(board, previous, id);
            previous = id;
        }
        return board;
    }
}
