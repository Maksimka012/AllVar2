using Common;
using HtmlAgilityPack;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Timers;

namespace Parser
{
    internal class Program
    {
        public static float TimeUpdate = 60;
        public static int Month = 1;
        public static string Url = "https://www.fa.ru/perm/";
        public static List<News> News = new List<News>();
        public static Stream StreamFile = File.Create("debug.txt");
        public static TextWriterTraceListener lisnter = new TextWriterTraceListener(StreamFile);
        public static System.Timers.Timer Timer;

        public static async Task Main(string[] args)
        {
            Trace.Listeners.Add(lisnter);
            Trace.AutoFlush = true;

            Console.WriteLine("Частота обновления: ");
            string time = Console.ReadLine();
            if(time!="")
                TimeUpdate = Convert.ToInt32(time);

            Console.WriteLine("Период: ");
            string period = Console.ReadLine();
            if (period != "")
                Month = Convert.ToInt32(period);

            Timer = new System.Timers.Timer(TimeUpdate*1000);
            Timer.Elapsed += TimerTick;
            Timer.Start();

            StartServer();

            Console.Read();
        }

        public static void StartServer()
        {
            IPAddress ip = IPAddress.Parse("127.0.0.1");
            IPEndPoint iPEndPoint = new IPEndPoint(ip, 5000);
            Socket Listner = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Listner.Bind(iPEndPoint);
            Listner.Listen(10);
            while (true)
            {
                Socket handler = Listner.Accept();
                byte[] Bytes = new byte[102400];
                int ByteLenght = handler.Receive(Bytes);
                string Message = Encoding.UTF8.GetString(Bytes, 0, ByteLenght);
                Command command = JsonConvert.DeserializeObject<Command>(Message);

                if(command.Message == "start")
                {
                    string response = JsonConvert.SerializeObject(News);
                    Bytes = Encoding.UTF8.GetBytes(response);
                    handler.Send(Bytes);
                }
            }
        }

        public static void TimerTick(object sender, ElapsedEventArgs e)
        {
            SyncGetContent();
        }
        public static async void SyncGetContent()
        {
            string Content = await GetContent();
            ParseContent(Content);
        }
        public static async Task<string> GetContent()
        {
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(Url);
                using (HttpWebResponse response = (HttpWebResponse)await request.GetResponseAsync())
                {
                    using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                    {
                        string Content = await reader.ReadToEndAsync();
                        return Content;
                    }
                }
            } catch (Exception ex)
            {
                return null;
            }
        }
        public static void ParseContent(string content)
        {
            try
            {
                News.Clear();
                HtmlDocument htmlDocument = new HtmlDocument();
                htmlDocument.LoadHtml(content);
                var Doc = htmlDocument.DocumentNode;
                var ListNews = Doc.SelectNodes("//article[@class='news-card']");

                foreach (var item in ListNews)
                {
                    string name = item.SelectSingleNode(".//h4[@class='news-card__title']").InnerText;
                    string desc = item.SelectSingleNode(".//p[@class='news-card__text']").InnerText;
                    string date = item.SelectSingleNode(".//div[@class='news-card__wrapper']").InnerText;
                    string src = item.SelectSingleNode(".//a[@class='news-card__link']").GetAttributeValue("href", "");

                    DateTime parseDate = DateTime.Parse(date);

                    News New = new News();
                    New.Name = name;
                    New.Desc = desc;
                    New.Date = parseDate;
                    New.Src = src;
                    News.Add(New);
                }
            } catch (Exception ex)
                {
                    Trace.WriteLine(ex);
                }

        }
    }
}
