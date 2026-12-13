/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 * 
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

using System.IO;
using System.Linq;

using LighthousePlaywright.Net;
using LighthousePlaywright.Net.Objects;

using Microsoft.Extensions.Configuration;

namespace YAF.Tests.LighthouseTests;

/// <summary>
/// The base of the lighthouse tests, starts the forum and runs the audits.
/// </summary>
public class Setup
{
    /// <summary>
    /// Gets or sets the test settings.
    /// </summary>
    /// <value>The test settings.</value>
    public TestConfig TestSettings { get; set; }

    /// <summary>
    /// starts the application and create playwright
    /// </summary>
    [OneTimeSetUp]
    public void SetUp()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath($"{Directory.GetCurrentDirectory()}..//..//..//.//..//")
            .AddJsonFile("appSettings.json", false, false)
            .AddEnvironmentVariables()
            .Build();

        this.TestSettings = configuration.GetSection("TestSettings").Get<TestConfig>();

        // The host is shared by all fixtures and stopped in the AssemblySetup
        WebTestingHostFactoryUtils.EnsureHostStarted(this.TestSettings);
    }

    /// <summary>
    /// The minimum score (0 - 1) of the accessibility, best practices and seo category.
    /// </summary>
    protected const decimal MinScore = 0.9m;

    /// <summary>
    /// The minimum performance score (0 - 1), lighthouse simulates a slow mobile device and network.
    /// </summary>
    protected const decimal MinPerformanceScore = 0.9m;

    /// <summary>
    /// Audits the page and checks the scores of all categories.
    /// </summary>
    /// <param name="path">The url of the page, relative to the forum url.</param>
    /// <param name="indexable">If the page can be indexed by search engines, only then the seo score is checked.</param>
    /// <param name="storageState">The playwright storage state file with the login cookies, or <c>null</c> for a guest.</param>
    protected async Task AuditAsync(string path, bool indexable, string storageState = null)
    {
        path = path.TrimStart('/');

        var reportName = $"lighthouse-{(storageState is null ? string.Empty : "user-")}{(path.Length == 0 ? "Index" : new string([.. path.Select(c => char.IsLetterOrDigit(c) ? c : '-')]))}";

        var lh = new Lighthouse(new Options
        {
            Reports = new Reports
            {
                Name = reportName,
                Formats = new Formats
                {
                    Html = true
                }
            }
        });

        var res = await lh.RunAsync(
            new AuditRequest($"{this.TestSettings.TestForumUrl}{path}") { StorageState = storageState });

        // the page could not be loaded (e.g. the server answered with an error), all scores are empty
        if (res.RuntimeError is not null)
        {
            Assert.Fail($"Lighthouse could not audit /{path}: {res.RuntimeError}");
        }

        await TestContext.Progress.WriteLineAsync(
            $"{reportName}: Performance {res.Performance}, Accessibility {res.Accessibility}, Best Practices {res.BestPractices}, SEO {res.Seo}");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(res.Accessibility, Is.GreaterThanOrEqualTo(MinScore), $"Accessibility of /{path}");

            Assert.That(res.BestPractices, Is.GreaterThanOrEqualTo(MinScore), $"Best Practices of /{path}");

            if (indexable)
            {
                Assert.That(res.Seo, Is.GreaterThanOrEqualTo(MinScore), $"SEO of /{path}");
            }

            Assert.That(res.Performance, Is.GreaterThanOrEqualTo(MinPerformanceScore), $"Performance of /{path}");
        }
    }

}