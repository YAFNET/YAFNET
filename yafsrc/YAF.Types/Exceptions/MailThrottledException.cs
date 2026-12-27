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

namespace YAF.Types.Exceptions;

using System;
using System.Runtime.Serialization;

/// <summary>
/// The mail server throttles the sending (e.g. the hourly mail limit of the hoster), the mails are not sent
/// until the pause is over.
/// </summary>
[Serializable]
public class MailThrottledException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MailThrottledException"/> class.
    /// </summary>
    /// <param name="pausedUntil">The time until no mails are sent.</param>
    /// <param name="innerException">The error of the mail server (null when the sending is already paused).</param>
    public MailThrottledException(DateTime pausedUntil, Exception innerException = null)
        : base($"The mail server throttles the sending, no mails are sent until {pausedUntil:t}", innerException)
    {
        this.PausedUntil = pausedUntil;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MailThrottledException"/> class.
    /// </summary>
    /// <param name="info">The serialization info.</param>
    /// <param name="context">The streaming context.</param>
    protected MailThrottledException(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
        this.PausedUntil = info.GetDateTime(nameof(this.PausedUntil));
    }

    /// <summary>
    /// Sets the <see cref="SerializationInfo"/> with information about the exception (including the end of the pause).
    /// </summary>
    /// <param name="info">The serialization info.</param>
    /// <param name="context">The streaming context.</param>
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);

        info.AddValue(nameof(this.PausedUntil), this.PausedUntil);
    }

    /// <summary>
    /// Gets the time until no mails are sent.
    /// </summary>
    public DateTime PausedUntil { get; }
}
