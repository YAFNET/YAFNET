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

namespace YAF.Tests.Utils.Extensions;

using System;
using System.Threading.Tasks;

using Microsoft.Playwright;

/// <summary>
/// Helpers for Host > Mail Queue (the host admin must be logged in).
/// </summary>
public static class MailQueueExtensions
{
    /// <summary>
    /// The waiting mails.
    /// </summary>
    public const int Pending = 0;

    /// <summary>
    /// The sent mails.
    /// </summary>
    public const int Sent = 1;

    /// <summary>
    /// The failed mails.
    /// </summary>
    public const int Failed = 2;

    /// <param name="page">
    /// The Page Instance
    /// </param>
    extension(IPage page)
    {
        /// <summary>
        /// Opens the mail queue with the mails of a state.
        /// </summary>
        /// <param name="testSettings">The test settings.</param>
        /// <param name="status">The state (-1 all).</param>
        /// <returns>The task.</returns>
        public async Task GotoMailQueueAsync(TestConfig testSettings, int status = -1)
        {
            await page.GotoAsync($"{testSettings.TestForumUrl}Admin/MailQueue?s={status}");
        }

        /// <summary>
        /// The row of the newest mail to an address in the list that is shown.
        /// </summary>
        /// <param name="toAddress">The recipient address.</param>
        /// <returns>The row.</returns>
        public ILocator MailQueueRow(string toAddress)
        {
            return page.Locator(".mail-row").Filter(new LocatorFilterOptions { HasText = toAddress }).First;
        }

        /// <summary>
        /// Waits until the mail to an address has the state (the mails are sent in the background), reloads the list.
        /// </summary>
        /// <param name="testSettings">The test settings.</param>
        /// <param name="toAddress">The recipient address.</param>
        /// <param name="status">The state.</param>
        /// <returns>If the mail has the state.</returns>
        public async Task<bool> WaitForMailQueueStatusAsync(TestConfig testSettings, string toAddress, int status)
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);

            while (true)
            {
                await page.GotoMailQueueAsync(testSettings, status);

                if (await page.MailQueueRow(toAddress).CountAsync() > 0)
                {
                    return true;
                }

                if (DateTime.UtcNow > deadline)
                {
                    return false;
                }

                await Task.Delay(1000);
            }
        }

        /// <summary>
        /// Sends the waiting and the failed mails now ("Send all now"), e.g. after a test stopped the mail server:
        /// the mails would be sent later in another test.
        /// </summary>
        /// <param name="testSettings">The test settings.</param>
        /// <returns>The task.</returns>
        public async Task SendAllQueuedMailsAsync(TestConfig testSettings)
        {
            await page.GotoMailQueueAsync(testSettings);

            var button = page.Locator("button[data-retry-all]");

            if (await button.CountAsync() > 0)
            {
                await page.SubmitAndWaitAsync(button);
            }
        }
    }
}
