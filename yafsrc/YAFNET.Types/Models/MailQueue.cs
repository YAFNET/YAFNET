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

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */


using ServiceStack.DataAnnotations;

namespace YAF.Types.Models;

/// <summary>
/// A mail of the mail queue: every mail of the forum is saved here first and sent by the mail queue, so a mail is
/// not lost when the mail server is not reachable, refuses it for a while or limits the mails per hour; the queue
/// sends it again later.
/// </summary>
[Serializable]
public class MailQueue : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("MailQueueID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets when the mail was queued (UTC).
    /// </summary>
    [Required]
    public DateTime Created { get; set; }

    /// <summary>
    /// Gets or sets the state (<see cref="Constants.MailQueueStatus"/>).
    /// </summary>
    [Required]
    [Index]
    [Default(0)]
    public int Status { get; set; }

    /// <summary>
    /// Gets or sets when the mail is sent next (UTC).
    /// </summary>
    [Required]
    [Index]
    public DateTime NextAttempt { get; set; }

    /// <summary>
    /// Gets or sets until when a sender works on the mail (UTC); a sender that stopped (e.g. the application was
    /// restarted) leaves the mail to the next sender after this time.
    /// </summary>
    public DateTime? LockedUntil { get; set; }

    /// <summary>
    /// Gets or sets the number of attempts.
    /// </summary>
    [Required]
    [Default(0)]
    public int Tries { get; set; }

    /// <summary>
    /// Gets or sets the recipients (shown in the mail queue).
    /// </summary>
    [Required]
    [StringLength(255)]
    public string ToEmail { get; set; }

    /// <summary>
    /// Gets or sets the subject (shown in the mail queue).
    /// </summary>
    [StringLength(255)]
    public string Subject { get; set; }

    /// <summary>
    /// Gets or sets the complete mail (MIME); removed when the mail is sent.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string Message { get; set; }

    /// <summary>
    /// Gets or sets the error of the last attempt.
    /// </summary>
    [StringLength(1000)]
    public string LastError { get; set; }

    /// <summary>
    /// Gets or sets when the mail server accepted the mail (UTC).
    /// </summary>
    public DateTime? SentOn { get; set; }

    /// <summary>
    /// Gets the state.
    /// </summary>
    [Ignore]
    public Constants.MailQueueStatus QueueStatus => (Constants.MailQueueStatus)this.Status;
}
