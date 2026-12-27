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

namespace YAF.Tests.UrlRewriter;

using System.Collections;
using System.Collections.Specialized;
using System.Configuration;
using System.IO;
using System.Net;
using System.Web;
using System.Xml;

using YAF.UrlRewriter;
using YAF.UrlRewriter.Actions;
using YAF.UrlRewriter.Conditions;
using YAF.UrlRewriter.Configuration;
using YAF.UrlRewriter.Errors;
using YAF.UrlRewriter.Logging;
using YAF.UrlRewriter.Parsers;
using YAF.UrlRewriter.Transforms;
using YAF.UrlRewriter.Utilities;

/// <summary>
/// Tests for the url rewriter: the rules of the UrlRewriter.config and the elements a rule can have
/// </summary>
[TestFixture]
public class RewriterEngineTests
{
    [TestCase("/topics/5-general", "/Default.aspx?g=topics&f=5")]
    [TestCase("/topics/5-general?tf=2", "/Default.aspx?g=topics&f=5&tf=2")]
    [TestCase("/topics/5-general/page3", "/Default.aspx?g=topics&f=5&p=3")]
    [TestCase("/topics/5-general/page3?tf=2", "/Default.aspx?g=topics&f=5&p=3&tf=2")]
    [TestCase("/category/2-support?x=1", "/Default.aspx?g=forum&c=2&x=1")]
    [TestCase("/posts/t7-welcome", "/Default.aspx?g=posts&t=7")]
    [TestCase("/posts/t7-welcome?find=unread", "/Default.aspx?g=posts&t=7&find=unread")]
    [TestCase("/posts/t7-welcome/page2?x=1", "/Default.aspx?g=posts&t=7&p=2&x=1")]
    [TestCase("/posts/m9-welcome", "/Default.aspx?g=posts&m=9")]
    [TestCase("/posts/m9-welcome?x=1", "/Default.aspx?g=posts&m=9&x=1")]
    [TestCase("/userprofile/3-bob", "/Default.aspx?g=userprofile&u=3")]
    [TestCase("/userprofile/3-bob?x=1", "/Default.aspx?g=userprofile&u=3&x=1")]
    [TestCase("/Admin/EditUser?u=3", "/Default.aspx?g=admin_EditUser&u=3")]
    [TestCase("/Profile/EditProfile", "/Default.aspx?g=profile_EditProfile")]
    [TestCase("/Account/Login?ReturnUrl=x", "/Default.aspx?g=account_Login&ReturnUrl=x")]
    [TestCase("/Moderate/Forums?f=1", "/Default.aspx?g=moderate_Forums&f=1")]
    [TestCase("/feed/2-f5-general", "/Default.aspx?g=feed&feed=2&f=5")]
    [TestCase("/feed/2-t5-welcome", "/Default.aspx?g=feed&feed=2&t=5")]
    [TestCase("/feed/2-c5-support", "/Default.aspx?g=feed&feed=2&c=5")]
    [TestCase("/feed/1-latestposts", "/Default.aspx?g=feed&feed=1")]
    [TestCase("/Search?search=a", "/Default.aspx?g=Search&search=a")]
    [TestCase("/Members.aspx", "/Default.aspx?g=Members")]
    [TestCase("/Members", "/Default.aspx?g=Members")]
    [Description("The addresses of the forum are rewritten to the page with all parameters")]
    public void Forum_Rules_Test(string url, string expected)
    {
        var context = Run(ForumRules(), url);

        Parameters(context.RewrittenPath).Should().Equal(Parameters(expected));
        context.RewrittenPath.Should().StartWith("/Default.aspx?");
    }

    [TestCase("/Content/forum.css")]
    [TestCase("/default.aspx?g=forum")]
    [TestCase("/api/Album")]
    [TestCase("/install/default.aspx")]
    [Description("Files, the api and the install wizard are not rewritten")]
    public void Forum_Rules_Without_Match_Test(string url)
    {
        Run(ForumRules(), url).RewrittenPath.Should().BeNull();
    }

    [Test]
    [Description("The rules work in a sub folder")]
    public void Forum_Rules_In_Sub_Folder_Test()
    {
        var context = new FakeContext("/forum/posts/t7-welcome") { ApplicationPath = "/forum" };

        Engine(ForumRules(), context).Rewrite();

        context.RewrittenPath.Should().StartWith("/forum/Default.aspx?g=posts&t=7");
    }

    [TestCase("10.0.0.5", "10.0.0.5", true)]
    [TestCase("10.0.0.5", "10.0.0.6", false)]
    [TestCase("10.0.0.0-10.0.0.255", "10.0.0.7", true)]
    [TestCase("10.0.0.255-10.0.0.0", "10.0.0.7", true)]
    [TestCase("10.0.0.0-10.0.0.255", "10.0.1.7", false)]
    [TestCase("10.0.0.*", "10.0.0.7", true)]
    [TestCase("10.0.*", "10.0.9.7", true)]
    [TestCase("10.*", "10.8.9.7", true)]
    [TestCase("10.*", "11.8.9.7", false)]
    [TestCase("10.*", "::1", false)]
    [Description("The condition address knows single addresses, ranges and wildcards")]
    public void Address_Test(string pattern, string address, bool expected)
    {
        var context = new FakeContext("/a");
        context.ServerVariables["REMOTE_ADDR"] = address;

        Engine($"<rewrite address='{pattern}' to='/b' />", context).Rewrite();

        (context.RewrittenPath == "/b").Should().Be(expected);
    }

    [TestCase("${lower(ABC)}", "abc")]
    [TestCase("${upper(abc)}", "ABC")]
    [TestCase("${encode(a b)}", "a+b")]
    [TestCase("${decode(a%2fb)}", "a/b")]
    [TestCase("${base64(forum)}", "Zm9ydW0=")]
    [TestCase("${base64decode(Zm9ydW0=)}", "forum")]
    [TestCase("${lower($1)}", "topic")]
    [TestCase("$<name>", "Topic")]
    [TestCase("$<missing>", "")]
    [TestCase("$12", "")]
    [TestCase("${colors:red}", "rot")]
    [TestCase("${colors:blue|none}", "none")]
    [TestCase("${colors:blue}", "")]
    [TestCase("${city}", "Berlin")]
    [TestCase("${setting}", "")]
    [TestCase("$$", "$")]
    [Description("The placeholders of a target are replaced")]
    public void Expand_Test(string target, string expected)
    {
        var rules = "<mapping name='colors'><map from='red' to='rot' /></mapping>" +
                    "<set property='city' value='Berlin' />" +
                    "<set-appsetting property='setting' key='No.Such.Setting' />" +
                    $"<rewrite url='^/(?&lt;name&gt;.+)$' to='/x?v={HttpUtility.HtmlEncode(target)}' />";

        // a group with a name has a number too
        Run(rules, "/Topic").RewrittenPath.Should().Be($"/x?v={expected}");
    }

    [Test]
    [Description("A group without a match is an empty text for a function")]
    public void Expand_Function_Without_Text_Test()
    {
        Run("<rewrite url='^/a(b)?$' to='/x?v=${lower($1)}' />", "/a").RewrittenPath.Should().Be("/x?v=");
    }

    [TestCase("${nothing(a)}")]
    [TestCase("${nothing:a}")]
    [Description("An unknown function or mapping is an error of the configuration")]
    public void Expand_Unknown_Function_Test(string target)
    {
        FluentActions.Invoking(() => Run($"<rewrite url='^/a$' to='/{target}' />", "/a")).Should()
            .Throw<ConfigurationErrorsException>();
    }

    [TestCase("true", 301)]
    [TestCase("false", 302)]
    [Description("A redirect sets the status and the location")]
    public void Redirect_Test(string permanent, int status)
    {
        var context = Run($"<redirect url='^/old/(.+)$' to='~/new/$1' permanent='{permanent}' />", "/old/a");

        context.Status.Should().Be((HttpStatusCode)status);
        context.RedirectLocation.Should().Be("/new/a");
        context.RewrittenPath.Should().BeNull();
    }

    [Test]
    [Description("Headers, cookies and properties are set, the property is an item of the request")]
    public void Set_And_Add_Test()
    {
        var context = new FakeContext("/a");
        context.ServerVariables["HTTPS"] = "on";
        context.RequestHeaders["X-Test"] = "1";
        context.RequestCookies.Add(new HttpCookie("old", "2"));

        Engine(
            "<add header='X-Forum' value='yaf' /><set cookie='seen' value='${X-Test}${old}' />" +
            "<set property='p' value='v' /><set status='201' />",
            context).Rewrite();

        context.ResponseHeaders["X-Forum"].Should().Be("yaf");
        context.ResponseCookies.Should().ContainSingle();
        context.ResponseCookies[0].Value.Should().Be("12");
        context.ResponseCookies[0].Secure.Should().BeTrue();
        context.ResponseCookies[0].HttpOnly.Should().BeTrue();
        context.Items["Rewriter.p"].Should().Be("v");
        context.Status.Should().Be(HttpStatusCode.Created);
    }

    [TestCase("forbidden", 403)]
    [TestCase("not-found", 404)]
    [TestCase("not-allowed", 405)]
    [TestCase("gone", 410)]
    [TestCase("not-implemented", 501)]
    [Description("The error elements end the request with their status, or call the error handler")]
    public void Error_Elements_Test(string element, int status)
    {
        FluentActions.Invoking(() => Run($"<{element} />", "/a")).Should().Throw<HttpException>()
            .Which.GetHttpCode().Should().Be(status);

        var context = Run($"<error-handler code='{status}' url='/oops.aspx' /><{element} />", "/a");

        context.Status.Should().Be((HttpStatusCode)status);
        context.Handler.Should().BeOfType<DefaultErrorHandler>();
    }

    [Test]
    [Description("An error of the error handler is an error 500, a http error is kept")]
    public void Error_Handler_Fails_Test()
    {
        const string Rules = "<error-handler code='404' url='/oops.aspx' /><not-found />";

        FluentActions.Invoking(() => Engine(Rules, new FakeContext("/a") { HandlerError = new IOException() }).Rewrite())
            .Should().Throw<HttpException>().Which.GetHttpCode().Should().Be(500);

        FluentActions.Invoking(
                () => Engine(Rules, new FakeContext("/a") { HandlerError = new HttpException(418, "x") }).Rewrite())
            .Should().Throw<HttpException>().Which.GetHttpCode().Should().Be(418);
    }

    [TestCase("GET", "GET,HEAD", true)]
    [TestCase("POST", "GET,HEAD", false)]
    [TestCase("POST", "*", true)]
    [Description("The condition method")]
    public void Method_Test(string method, string pattern, bool expected)
    {
        var context = new FakeContext("/a") { HttpMethod = method };

        Engine($"<rewrite method='{pattern}' to='/b' />", context).Rewrite();

        (context.RewrittenPath == "/b").Should().Be(expected);
    }

    [TestCase("<if header='X-Test' match='^1$'><rewrite to='/b' /></if>", true)]
    [TestCase("<if header='X-Test' match='^2$'><rewrite to='/b' /></if>", false)]
    [TestCase("<if header='X-Other' match='1'><rewrite to='/b' /></if>", false)]
    [TestCase("<unless header='X-Test' match='^2$'><rewrite to='/b' /></unless>", true)]
    [TestCase("<unless header='X-Test' match='^1$'><rewrite to='/b' /></unless>", false)]
    [TestCase("<if url='^/a$'><and property='X-Test' match='1' /><rewrite to='/b' /></if>", true)]
    [TestCase("<if url='^/a$'><and property='X-Test' match='2' /><rewrite to='/b' /></if>", false)]
    [TestCase("<if url='^/a$'><rewrite url='^/z$' to='/c' /><!-- x --><rewrite to='/b' processing='stop' /></if>", true)]
    [TestCase("<rewrite exists='~/' to='/b' />", true)]
    [TestCase("<rewrite exists='~/missing.txt' to='/b' />", false)]
    [TestCase("<rewrite exists='~/error' to='/b' />", false)]
    [Description("The conditions of the elements")]
    public void Conditions_Test(string rules, bool expected)
    {
        var context = new FakeContext("/a");
        context.RequestHeaders["X-Test"] = "1";

        Engine(rules, context).Rewrite();

        (context.RewrittenPath == "/b").Should().Be(expected);
    }

    [Test]
    [Description("The rules are processed again after a restart, but not without an end")]
    public void Restart_Test()
    {
        Run("<rewrite url='^/b$' to='/c' processing='stop' /><rewrite url='^/a$' to='/b' processing='restart' />", "/a")
            .RewrittenPath.Should().Be("/c");

        FluentActions.Invoking(() => Run("<rewrite to='/b' processing='restart' />", "/a")).Should()
            .Throw<InvalidOperationException>();
    }

    [TestCase("<nothing />")]
    [TestCase("<rewrite url='a' />")]
    [TestCase("<rewrite to='/b' processing='later' />")]
    [TestCase("<rewrite to='/b'><if /></rewrite>")]
    [TestCase("<redirect to='/b' permanent='maybe' />")]
    [TestCase("<set status='abc' />")]
    [TestCase("<set />")]
    [TestCase("<if url='a'><set /></if>")]
    [TestCase("<set-appsetting property='' key='a' />")]
    [TestCase("<not-found a='b' />")]
    [TestCase("<mapping name='a'><other /></mapping>")]
    [TestCase("<error-handler code='404' />")]
    [TestCase("<error-handler code='abc' url='/a' />")]
    [TestCase("<error-handler code='404' type='System.Object, mscorlib' />")]
    [TestCase("<register transform='System.Object, mscorlib' />")]
    [TestCase("<register transform='System.Object, mscorlib'><a /></register>")]
    [TestCase("<register logger='System.Object, mscorlib'><a /></register>")]
    [TestCase("<register parser='System.Object, mscorlib'><a /></register>")]
    [Description("A wrong rule is an error of the configuration")]
    public void Wrong_Configuration_Test(string rules)
    {
        FluentActions.Invoking(() => Configuration(rules)).Should().Throw<ConfigurationErrorsException>();
    }

    [TestCase("<register transform='NoAssembly' />")]
    [TestCase("<register transform=', mscorlib' />")]
    [TestCase("<register transform='System.Object,' />")]
    [Description("A type needs a name and an assembly")]
    public void Wrong_Type_Test(string rules)
    {
        FluentActions.Invoking(() => Configuration(rules)).Should().Throw<ArgumentOutOfRangeException>();
    }

    [Test]
    [Description("Without the section the configuration can not be read")]
    public void Missing_Section_Test()
    {
        FluentActions.Invoking(() => new RewriterConfiguration(new FakeConfigurationManager(null))).Should()
            .Throw<ConfigurationErrorsException>();
        FluentActions.Invoking(() => new RewriterConfiguration(null)).Should().Throw<ArgumentNullException>();
        FluentActions.Invoking(() => new RewriterConfiguration()).Should().Throw<ConfigurationErrorsException>();
    }

    [Test]
    [Description("Own transforms, parsers, loggers and error handlers, and the default documents")]
    public void Register_Test()
    {
        var assembly = typeof(RewriterEngineTests).Assembly.GetName().Name;

        var configuration = Configuration(
            $"<register transform='{typeof(ReverseTransform).FullName}, {assembly}' />" +
            $"<register parser='{typeof(NeverParser).FullName}, {assembly}' />" +
            $"<register parser='{typeof(NothingParser).FullName}, {assembly}' />" +
            $"<register logger='{typeof(TraceLogger).FullName}, YAF.UrlRewriter' /><register />" +
            $"<error-handler code='404' type='{typeof(OwnHandler).FullName}, {assembly}' />" +
            "<default-documents><document>default.aspx</document><other /></default-documents>" +
            "<nothing /><rewrite never='1' to='/b' /><rewrite to='/${reverse(abc)}' />");

        configuration.Logger.Should().BeOfType<TraceLogger>();
        configuration.ErrorHandlers[404].Should().BeOfType<OwnHandler>();
        configuration.DefaultDocuments.Cast<string>().Should().Equal("default.aspx");
        configuration.XPoweredBy.Should().NotBeNullOrEmpty();

        var context = new FakeContext("/a");

        new RewriterEngine(context, configuration.ConfigurationManager, configuration).Rewrite();

        context.RewrittenPath.Should().Be("/cba");
    }

    [Test]
    [Description("The loggers take all kinds of messages")]
    public void Logger_Test()
    {
        foreach (var logger in new IRewriteLogger[] { new NullLogger(), new TraceLogger() })
        {
            FluentActions.Invoking(
                () =>
                {
                    logger.Debug("a");
                    logger.Info("a");
                    logger.Warn("a");
                    logger.Error("a");
                    logger.Error("a", new IOException("b"));
                }).Should().NotThrow();
        }
    }

    [Test]
    [Description("The address and the query strings are kept for the forum")]
    public void Raw_Url_Test()
    {
        var context = new FakeContext("/a+b?x=1");
        var engine = Engine("<rewrite url='^/a b' to='/c?y=2' />", context);

        engine.Rewrite();

        engine.RawUrl.Should().Be("/a b?x=1");
        engine.OriginalQueryString.Should().Be("x=1");
        engine.QueryString.Should().Be("y=2");
    }

    [Test]
    [Description("IPRange compares only addresses of the same kind")]
    public void IPRange_Compare_Test()
    {
        var address = IPAddress.Parse("10.0.0.1");

        FluentActions.Invoking(() => IPRange.Compare(null, address)).Should().Throw<ArgumentNullException>();
        FluentActions.Invoking(() => IPRange.Compare(address, null)).Should().Throw<ArgumentNullException>();
        FluentActions.Invoking(() => IPRange.Compare(address, IPAddress.IPv6Loopback)).Should()
            .Throw<ArgumentOutOfRangeException>();
        new IPRange(address).InRange(null).Should().BeFalse();
    }

    private static string ForumRules()
    {
        var document = new XmlDocument();
        document.Load(Path.Combine(TestContext.CurrentContext.TestDirectory, "UrlRewriter.config"));

        return document.DocumentElement.InnerXml;
    }

    private static FakeContext Run(string rules, string url)
    {
        var context = new FakeContext(url);

        Engine(rules, context).Rewrite();

        return context;
    }

    private static RewriterEngine Engine(string rules, IHttpContext context)
    {
        var configuration = Configuration(rules);

        return new RewriterEngine(context, configuration.ConfigurationManager, configuration);
    }

    private static RewriterConfiguration Configuration(string rules)
    {
        var document = new XmlDocument();
        document.LoadXml($"<rewriter>{rules}</rewriter>");

        // the section goes the same way as in the web.config
        IConfigurationSectionHandler handler = new RewriterConfigurationSectionHandler();

        return new RewriterConfiguration(
            new FakeConfigurationManager(handler.Create(null, null, document.DocumentElement)));
    }

    private static List<string> Parameters(string url)
    {
        // an empty parameter (e.g. the end of "f=5&") has no effect
        return url.Substring(url.IndexOf('?') + 1).Split('&').Where(p => p.Length > 0).ToList();
    }

    public class ReverseTransform : IRewriteTransform
    {
        public string Name => "reverse";

        public string ApplyTransform(string input)
        {
            return new string(input.Reverse().ToArray());
        }
    }

    public class NeverParser : IRewriteConditionParser
    {
        public IRewriteCondition Parse(XmlNode node)
        {
            return node.Attributes["never"] is null
                ? null
                : new NegativeCondition(new MethodCondition("*"));
        }
    }

    public class NothingParser : RewriteActionParserBase
    {
        public override string Name => "nothing";

        public override bool AllowsNestedActions => false;

        public override bool AllowsAttributes => false;

        public override IRewriteAction Parse(XmlNode node, IRewriterConfiguration config)
        {
            return new SetPropertyAction("nothing", string.Empty);
        }
    }

    public class OwnHandler : IRewriteErrorHandler
    {
        public void HandleError(HttpContext context)
        {
            // nothing to do
        }
    }

    private sealed class FakeConfigurationManager(object section) : IConfigurationManager
    {
        public NameValueCollection AppSettings { get; } = [];

        public object GetSection(string sectionName)
        {
            return section;
        }
    }

    private sealed class FakeContext(string url) : IHttpContext
    {
        public string ApplicationPath { get; set; } = "/";

        public string RawUrl => url;

        public Uri RequestUrl { get; } = new($"http://localhost{url}");

        public IDictionary Items { get; } = new Hashtable();

        public string HttpMethod { get; set; } = "GET";

        public NameValueCollection ServerVariables { get; } = [];

        public NameValueCollection RequestHeaders { get; } = [];

        public HttpCookieCollection RequestCookies { get; } = [];

        public NameValueCollection ResponseHeaders { get; } = [];

        public List<HttpCookie> ResponseCookies { get; } = [];

        public HttpStatusCode Status { get; private set; }

        public string RewrittenPath { get; private set; }

        public string RedirectLocation { get; private set; }

        public IRewriteErrorHandler Handler { get; private set; }

        public Exception HandlerError { get; set; }

        public string MapPath(string path)
        {
            return path.EndsWith("error")
                ? throw new HttpException()
                : path.Replace("~/", $"{TestContext.CurrentContext.TestDirectory}/");
        }

        public void SetStatusCode(HttpStatusCode code)
        {
            this.Status = code;
        }

        public void RewritePath(string path)
        {
            this.RewrittenPath = path;
        }

        public void SetRedirectLocation(string location)
        {
            this.RedirectLocation = location;
        }

        public void SetResponseHeader(string name, string value)
        {
            this.ResponseHeaders[name] = value;
        }

        public void SetResponseCookie(HttpCookie cookie)
        {
            this.ResponseCookies.Add(cookie);
        }

        public void HandleError(IRewriteErrorHandler handler)
        {
            this.Handler = handler;

            if (this.HandlerError != null)
            {
                throw this.HandlerError;
            }
        }
    }
}
