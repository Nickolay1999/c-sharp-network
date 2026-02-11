using UnityEngine;
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Text;
using System.IO;
using UnityEngine.XR;

public class NetwokingManager
{
    public int PORT = 6666;
    public string ADDRESS = "192.168.43.1";
    //public string ADDRESS = "localhost";
    TcpClient client = null;
    Socket multicastSocket = null;
    NetworkStream stream;
    StreamWriter writer;
    public bool isConnect = false;
    bool isFirstTime = true;
    public static bool vis = false;
    string strMsg = "";
    LicenseSettings lic;
    public JSONInput jsonInput;
    public JSONOutput jsonOutput;
    string path = "/storage/emulated/0/360Content/";
    string PCpath = "/Application.dataPath/Resources/";
    public bool PCTEST = false;
   public int deviceNumber = -1;
    //=========================
    //string str = "";
    Thread myThread;
    //=========================
    public void ToQuit()
    {

        if (stream != null) stream.Close();
        if (client != null) client.Close();
        if (writer != null) writer.Close();
        if (myThread != null) myThread.Abort();
        if (myThread != null) myThread.Interrupt();
        FadeInOut.instance.SetFullAlpha();
        //Application.Quit();
    }

    // Use this for initialization
    public NetwokingManager(LicenseSettings lics)
    {
        if (PCTEST)
        {
            path = PCpath;
        }

        lic = lics;
        deviceNumber = getDeviceNumber(); //-файл id.txt должен лежать в папку 360Сontent
        myThread = new Thread(new ThreadStart(ClientThread));
        myThread.Start(); // запускаем поток         
        jsonOutput = new JSONOutput();
        jsonInput = new JSONInput();

      
        Debug.Log("Starting!");
    }
    public NetwokingManager(int i)
    {
        deviceNumber = i; 
        myThread = new Thread(new ThreadStart(ClientThread));
        myThread.Start(); // запускаем поток         
        jsonOutput = new JSONOutput();
        jsonInput = new JSONInput();

        Debug.Log("Starting!");
    }

    public string getMsg()
    {
        return strMsg;
    }
    public void ClientThread()
    {

        IPEndPoint ipep = new IPEndPoint(IPAddress.Any, 8888);

        multicastSocket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        multicastSocket.Bind(ipep);

        IPAddress ip = IPAddress.Parse("224.0.0.3");

        multicastSocket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.AddMembership, new MulticastOption(ip, IPAddress.Any));
        byte[] b = new byte[1024];
        string msg = ADDRESS;
        while (true)
        {
            bool mobileNetwork = false;
            if (GetLocalIPAddress().Contains("192.168.43.")) { mobileNetwork = true; }
            else
            {
                multicastSocket.Receive(b);
                string str = System.Text.Encoding.ASCII.GetString(b, 0, b.Length);
                 msg = str.Trim();
            }
            string[] s = msg.Split('.');
            if (s.Length == 4 || mobileNetwork)
            {
               ADDRESS = msg;
                try
                {
                    // Console.Write("Введите сообщение: ");
                    Debug.Log("try");
                    isConnect = Connection();
                    //Debug.Log("well");
                    isFirstTime = false;
                    //jsonOutput.deviceNumber = deviceNumber;
                    jsonOutput.from = "vrmask:" + deviceNumber;
                    jsonOutput.to = "server";
                    jsonOutput.versionfor = lic.suport_company; ;
                    jsonOutput.status = "connecting";
                    Send();
                    jsonOutput.status = "work";

                    StreamReader reader = new StreamReader(stream);
                    string message = "";
                    while ((message = reader.ReadLine()) != null)
                    {
                        Debug.Log("Получен ответ: " + message);
                        JsonUtility.FromJsonOverwrite(message, jsonInput);
                        jsonInput.commandType = "controll";
                        //Debug.Log(jsonInput.command);
                        strMsg = message;
                    }
                    //Debug.Log("1");
                    if (reader != null) reader.Close();
                    if (writer != null) writer.Close();
                    if (stream != null) stream.Close();
                }
                catch (Exception ex)
                {
                    //Debug.Log(ex.Message);
                }
                if (client != null)
                    client.Close();

                //multicastSocket.Close();
                isFirstTime = true;

                //Debug.Log("disconnect ");
            }
        }
    }
    public static string GetLocalIPAddress()
    {
        var host = Dns.GetHostEntry(Dns.GetHostName());
        foreach (var ip in host.AddressList)
        {
            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                return ip.ToString();
            }
        }
        throw new Exception("No network adapters with an IPv4 address in the system!");
    }
    public void Send()
    {
        String s = JsonUtility.ToJson(jsonOutput);
        if (client != null)
        {
            string message = s;
            writer = new StreamWriter(stream);
            writer.WriteLine(message);
            writer.Flush();
            jsonOutput.playlist = "";
        }
    }
    bool Connection()
    {
        //client = new TcpClient(ADDRESS, PORT);

        client = new TcpClient ();
        client.Connect(ADDRESS,PORT);
        stream = client.GetStream();
        return client.Connected;
    }

    int getDeviceNumber()
    {
        if (PCTEST) {
            return (int)UnityEngine.Random.Range(0, 100);
        }
        else
        {
            try
            {
                using (StreamReader sr = new StreamReader(path + "id.txt"))
                {
                    String line = sr.ReadToEnd();
                    return int.Parse(line.Split('_')[0]);
                }
            }
            catch (Exception e)
            {
                Debug.Log("The file could not be read:");
                Debug.Log(e.Message);
            }
        }
        return -1;
    }

    [Serializable]
    public class JSONInput
    {
        public string id = "";
        public string command = "";
        public string commandType = "";
        public string status = "";
        public string args = "";
        public string from = "";
        public string videoName = "";
    }
    /// <summary>
    /// from = ml:N , N - device number. 
    /// to = rc|sb|lb|vrpult|vrmask , rc for remoute controller,sb for scoreboard and lb for leaderboard;
    /// status = connecting|plaing|stop
    /// </summary>
    [Serializable]
    public class JSONOutput
    {
        public string from = "vrmask:";
        public string to = "server";
        public string VideoName = "name";
        public string VideoStatus = "status";
        public string versionfor = "";
        public string VideoTextProgress = "";
        public long VideoProgress = 50;
        public long VideoDuration = 100;
        public int batterylevel = 100;
        public int temperaturelevel = 15;
        public string status = "connecting";
        public string playlist="";
    }
}