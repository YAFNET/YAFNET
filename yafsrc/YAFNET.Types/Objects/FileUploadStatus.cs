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

namespace YAF.Types.Objects;

/// <summary>
/// The status of an uploaded file that the upload api returns to the upload script.
/// </summary>
public class FilesUploadStatus
{
    /// <summary>
    /// The path of the upload handler.
    /// </summary>
    public const string HandlerPath = "/";

    /// <summary>
    /// Initializes a new instance of the <see cref="FilesUploadStatus"/> class.
    /// </summary>
    public FilesUploadStatus()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FilesUploadStatus"/> class.
    /// </summary>
    /// <param name="fileName">
    /// The name of the file.
    /// </param>
    /// <param name="fileLength">
    /// The size of the file in bytes.
    /// </param>
    /// <param name="fileID">
    /// The id of the stored file (attachment).
    /// </param>
    public FilesUploadStatus(string fileName, int fileLength, int fileID)
    {
        this.SetValues(fileName, fileLength, fileID);
    }

    /// <summary>
    /// Gets or sets the name of the file.
    /// </summary>
    /// <value>
    /// The name of the file.
    /// </value>
    public string name { get; set; }

    /// <summary>
    /// Gets or sets the size of the file in bytes.
    /// </summary>
    /// <value>
    /// The size of the file.
    /// </value>
    public int size { get; set; }

    /// <summary>
    /// Gets or sets the progress of the upload (<c>1.0</c> when the upload is complete).
    /// </summary>
    /// <value>
    /// The progress of the upload.
    /// </value>
    public string progress { get; set; }

    /// <summary>
    /// Gets or sets the id of the stored file (attachment).
    /// </summary>
    /// <value>
    /// The id of the file.
    /// </value>
    public int fileID { get; set; }

    /// <summary>
    /// Gets or sets the error message if the upload failed.
    /// </summary>
    /// <value>
    /// The error message.
    /// </value>
    public string error { get; set; }

    /// <summary>
    /// Sets the values of a completed upload.
    /// </summary>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="fileLength">The size of the file in bytes.</param>
    /// <param name="fileId">The id of the stored file (attachment).</param>
    private void SetValues(string fileName, int fileLength, int fileId)
    {
        this.name = fileName;
        this.size = fileLength;
        this.progress = "1.0";
        this.fileID = fileId;
    }
}