/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Tests.Services;

using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;

/// <summary>
/// The location of an IP address from the service of the host settings (a local web server here).
/// </summary>
[TestFixture]
[NonParallelizable]
public class IpInfoServiceTests
{
    private TestBoardContext board;

    private HttpListener server;

    private string answer;

    private string requested;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext();
        this.requested = null;

        var port = FreePort();

        this.server = new HttpListener();
        this.server.Prefixes.Add($"http://localhost:{port}/");
        this.server.Start();

        _ = Task.Run(this.AnswerAsync);

        this.board.BoardSettings.EnableIPInfoService = true;
        this.board.BoardSettings.IPLocatorUrlPath = $"http://localhost:{port}/?ip={{0}}";
    }

    [TearDown]
    public void TearDown()
    {
        this.server.Close();
        this.board.Dispose();
    }

    [Test]
    [Description("The answer of the service is the location")]
    public void Location_Test()
    {
        this.answer = """{"statusCode":"OK","ipAddress":"8.8.8.8","countryCode":"US","countryName":"United States","regionName":"California","cityName":"Mountain View","zipCode":"94043","latitude":"37.4","longitude":"-122.0","timeZone":"-08:00"}""";

        var location = this.Locate();

        this.requested.Should().Be("/?ip=8.8.8.8&format=json");
        location.CountryCode.Should().Be("US");
        location.CountryName.Should().Be("United States");
        location.regionName.Should().Be("California");
        location.CityName.Should().Be("Mountain View");
        location.IpAddress.Should().Be("8.8.8.8");
        location.ZipCode.Should().Be("94043");
        location.Latitude.Should().Be("37.4");
        location.Longitude.Should().Be("-122.0");
        location.TimeZone.Should().Be("-08:00");
    }

    [TestCase("""{"statusCode":"ERROR","statusMessage":"Invalid API key."}""")]
    [TestCase("""{"error":"not found"}""")]
    [TestCase("<html>Service Unavailable</html>")]
    [TestCase("")]
    [Description("An answer that is no location is no error (without a status it was one)")]
    public void No_Location_Test(string text)
    {
        this.answer = text;

        this.Locate().Should().BeNull();
        this.requested.Should().NotBeNull();
    }

    [Test]
    [Description("The service is not asked if it is off, has no address, or the user has no ip")]
    public void Not_Asked_Test()
    {
        this.answer = """{"statusCode":"OK"}""";

        this.Locate(null).Should().BeNull();

        this.board.BoardSettings.EnableIPInfoService = false;
        this.Locate().Should().BeNull();

        this.board.BoardSettings.EnableIPInfoService = true;
        this.board.BoardSettings.IPLocatorUrlPath = string.Empty;
        this.Locate().Should().BeNull();

        this.requested.Should().BeNull();
    }

    private Types.Objects.IpLocator Locate(string ip = "8.8.8.8")
    {
        return new IpInfoService(this.board.Resolve<IServiceLocator>()).GetUserIpLocator(ip);
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        return port;
    }

    private async Task AnswerAsync()
    {
        try
        {
            while (this.server.IsListening)
            {
                var context = await this.server.GetContextAsync();
                this.requested = context.Request.RawUrl;

                var bytes = Encoding.UTF8.GetBytes(this.answer);
                context.Response.OutputStream.Write(bytes, 0, bytes.Length);
                context.Response.Close();
            }
        }
        catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
        {
            // the test is done
        }
    }
}
