namespace MiniGate.Services;

/// <summary>Địa chỉ của các app trong hệ: thanh ứng dụng của app nào cũng gọi MiniGate từ trình duyệt. Cùng danh sách với appEdgeRouter.js.</summary>
public static class FleetOrigins
{
    private static readonly HashSet<string> Hosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "dropshipopsvn.onrender.com", "vinacore-dropshipopsvn.vercel.app",
        "macroflowatlas.onrender.com", "vinacore-macroflowatlas.vercel.app",
        "miniaccounting-ezw7.onrender.com", "vinacore-miniaccounting.vercel.app",
        "minibooking-v2.onrender.com", "vinacore-minibooking.vercel.app",
        "minicontract-512u.onrender.com", "vinacore-minicontract.vercel.app",
        "minicopilothub.onrender.com", "vinacore-minicopilothub.vercel.app",
        "minicskh-2afa.onrender.com", "vinacore-minicskh.vercel.app",
        "minidevhub-pxrc.onrender.com", "vinacore-minidevhub.vercel.app",
        "minidms-v2.onrender.com", "vinacore-minidms.vercel.app",
        "miniform-v2.onrender.com", "vinacore-miniform.vercel.app",
        "minigate-iskv.onrender.com", "vinacore-minigate.vercel.app",
        "minigeo.onrender.com", "vinacore-minigeo.vercel.app",
        "minihcc-uwy3.onrender.com", "vinacore-minihcc.vercel.app",
        "minihr-yukw.onrender.com", "vinacore-minihr.vercel.app",
        "minihtc-vbx1.onrender.com", "vinacore-minihtc.vercel.app",
        "miniinsurance-n1vy.onrender.com", "vinacore-miniinsurance.vercel.app",
        "miniloyalty-28im.onrender.com", "vinacore-miniloyalty.vercel.app",
        "minimobile-v2.onrender.com", "vinacore-minimobile.vercel.app",
        "mininotify-take.onrender.com", "vinacore-mininotify.vercel.app",
        "miniorigin-huug.onrender.com", "vinacore-miniorigin.vercel.app",
        "miniparts-yzv3.onrender.com", "vinacore-miniparts.vercel.app",
        "minipay-yvvf.onrender.com", "vinacore-minipay.vercel.app",
        "minipim-26na.onrender.com", "vinacore-minipim.vercel.app",
        "minipricing-8wsn.onrender.com", "vinacore-minipricing.vercel.app",
        "minipromo.onrender.com", "vinacore-minipromo.vercel.app",
        "minirbac-0tip.onrender.com", "vinacore-minirbac.vercel.app",
        "minireconcile-v2.onrender.com", "vinacore-minireconcile.vercel.app",
        "minisales-v2.onrender.com", "vinacore-minisales.vercel.app",
        "miniservice-ev12.onrender.com", "vinacore-miniservice.vercel.app",
        "minishowroom-b4f4.onrender.com", "vinacore-minishowroom.vercel.app",
        "minisign.onrender.com", "vinacore-minisign.vercel.app",
        "minisso-pw2f.onrender.com", "vinacore-minisso.vercel.app",
        "ministamp-adcz.onrender.com", "vinacore-ministamp.vercel.app",
        "minitrace-pfb4.onrender.com", "vinacore-minitrace.vercel.app",
        "minitvan.onrender.com", "vinacore-minitvan.vercel.app",
        "minivehicle-x8ln.onrender.com", "vinacore-minivehicle.vercel.app",
        "miniveloca-yyff.onrender.com", "vinacore-miniveloca.vercel.app",
        "miniwms-iegk.onrender.com", "vinacore-miniwms.vercel.app",
        "personalopshub.onrender.com", "vinacore-personalopshub.vercel.app",
        "qinvoicelite.onrender.com", "vinacore-qinvoicelite.vercel.app",
        "minisso-pw2f.onrender.com", "vinacore-renderUrl.vercel.app",
    };

    public static bool Contains(string host) => Hosts.Contains(host);
}
