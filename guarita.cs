// Launcher do Controle de Guarita (sem janela de console). Compilar: compilar-exe.bat
// Faz: acha o servidor da guarita (data\servidor.json); se nao houver, liga o node portatil (runtime\node.exe) e abre a tela em tela cheia.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

static class Guarita
{
    static string Raiz = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
    static string Dados { get { return Path.Combine(Raiz, "data"); } }
    static string Arq { get { return Path.Combine(Dados, "servidor.json"); } }
    static string Trava { get { return Path.Combine(Dados, "iniciando.lock"); } }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0].ToLower() == "/atalho") return Atalho(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Atalho criado na Área de Trabalho.");
        if (args.Length > 0 && args[0].ToLower() == "/inicializacao") return Atalho(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Vai abrir sozinho ao ligar este computador.");
        try
        {
            Directory.CreateDirectory(Dados);
            string url = Vivo();
            if (url == null) url = Ligar();
            if (url == null)
            {
                string quem = "";
                try
                {
                    Dictionary<string, object> s = Ler();
                    if (s != null) quem = " O servidor está no PC " + s["host"] + "; se ele estiver ligado, falta liberar a porta " + s["port"] + " no firewall dele (liberar-firewall.bat, como administrador).";
                }
                catch { }
                MessageBox.Show("Não consegui abrir o Controle de Guarita." + quem, "Controle de Guarita", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
            Abrir(url);
            return 0;
        }
        catch (Exception e)
        {
            MessageBox.Show("Erro ao abrir o Controle de Guarita:\n" + e.Message, "Controle de Guarita", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    static Dictionary<string, object> Ler()
    {
        if (!File.Exists(Arq)) return null;
        string txt;
        using (FileStream f = new FileStream(Arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (StreamReader r = new StreamReader(f)) txt = r.ReadToEnd();
        return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(txt);
    }

    // devolve a URL se ha servidor respondendo (batimento recente + porta abre), senao null
    static string Vivo()
    {
        Dictionary<string, object> s;
        try { s = Ler(); } catch { return null; }
        if (s == null) return null;
        long agora = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;
        if (agora - Convert.ToInt64(s["beat"]) > 25000) return null;
        int porta = Convert.ToInt32(s["port"]);
        List<string> alvos = new List<string>();
        if (string.Equals(Convert.ToString(s["host"]), Environment.MachineName, StringComparison.OrdinalIgnoreCase)) alvos.Add("localhost");
        else
        {
            object lista;
            if (s.TryGetValue("ips", out lista) && lista is System.Collections.IEnumerable)
                foreach (object o in (System.Collections.IEnumerable)lista) if (o != null && !alvos.Contains(o.ToString())) alvos.Add(o.ToString());
            if (s.ContainsKey("ip") && s["ip"] != null && !alvos.Contains(s["ip"].ToString())) alvos.Add(s["ip"].ToString());
        }
        foreach (string a in alvos)
        {
            using (TcpClient c = new TcpClient())
            {
                try
                {
                    IAsyncResult ar = c.BeginConnect(a, porta, null, null);
                    if (ar.AsyncWaitHandle.WaitOne(2500) && c.Connected) return "http://" + a + ":" + porta;
                }
                catch { }
            }
        }
        return null;
    }

    static string Ligar()
    {
        string url = null;
        bool tenho = false;
        for (int i = 0; i < 45 && url == null; i++)
        {
            try
            {
                if (File.Exists(Trava) && (DateTime.Now - File.GetLastWriteTime(Trava)).TotalSeconds > 60) File.Delete(Trava);
                using (new FileStream(Trava, FileMode.CreateNew)) { }
                tenho = true; break;
            }
            catch { }
            Thread.Sleep(1000);
            url = Vivo();
        }
        if (url != null) return url;
        try
        {
            string node = Path.Combine(Raiz, "runtime\\node.exe");
            if (!File.Exists(node)) throw new Exception("A pasta runtime está incompleta (falta node.exe).");
            ProcessStartInfo p = new ProcessStartInfo(node, "\"" + Path.Combine(Raiz, "server.js") + "\"");
            p.WorkingDirectory = Path.GetTempPath();
            p.UseShellExecute = false; p.CreateNoWindow = true; p.WindowStyle = ProcessWindowStyle.Hidden;
            Process.Start(p);
            for (int i = 0; i < 40 && url == null; i++) { Thread.Sleep(1000); url = Vivo(); }
        }
        finally { if (tenho) { try { File.Delete(Trava); } catch { } } }
        return url;
    }

    static void Abrir(string url)
    {
        string[] candidatos = {
            Env("ProgramFiles") + "\\Google\\Chrome\\Application\\chrome.exe",
            Env("ProgramFiles(x86)") + "\\Google\\Chrome\\Application\\chrome.exe",
            Env("LocalAppData") + "\\Google\\Chrome\\Application\\chrome.exe",
            Env("ProgramFiles(x86)") + "\\Microsoft\\Edge\\Application\\msedge.exe",
            Env("ProgramFiles") + "\\Microsoft\\Edge\\Application\\msedge.exe" };
        string nav = null;
        foreach (string c in candidatos) if (File.Exists(c)) { nav = c; break; }
        if (nav == null) { Process.Start(url); return; }
        // perfil proprio: o modo tela cheia vale mesmo com o navegador ja aberto
        string perfil = Path.Combine(Env("LocalAppData"), "ControleGuarita\\perfil");
        Process.Start(nav, "--user-data-dir=\"" + perfil + "\" --start-fullscreen --app=" + url + " --no-first-run --no-default-browser-check");
    }

    static string Env(string n) { return Environment.GetEnvironmentVariable(n) ?? ""; }

    static int Atalho(string pasta, string msg)
    {
        Type t = Type.GetTypeFromProgID("WScript.Shell");
        object sh = Activator.CreateInstance(t);
        object a = t.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, sh, new object[] { Path.Combine(pasta, "Controle de Guarita.lnk") });
        Type ta = a.GetType();
        string exe = Path.Combine(Raiz, "Controle de Guarita.exe");
        ta.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, a, new object[] { exe });
        ta.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, a, new object[] { Raiz });
        ta.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, a, new object[] { "Controle de Guarita" });
        ta.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, a, null);
        MessageBox.Show(msg, "Controle de Guarita", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return 0;
    }
}
