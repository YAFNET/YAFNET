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

namespace YAF.Types.Extensions;

using System.IO;

/// <summary>
/// Extension methods to read streams.
/// </summary>
public static class StreamExtensions
{
    /// <param name="theStream">
    /// The Stream.
    /// </param>
    extension(Stream theStream)
    {
        /// <summary>
        /// Reads the stream from its current position to the end as text (the encoding is detected, UTF-8 by default).
        /// </summary>
        /// <returns>
        /// The text of the stream.
        /// </returns>
        public string AsString()
        {
            var reader = new StreamReader(theStream);
            return reader.ReadToEnd();
        }

        /// <summary>
        /// Reads the whole stream (from the beginning) into a byte array; the stream must be seekable.
        /// </summary>
        /// <returns>
        /// The byte array.
        /// </returns>
        public byte[] ToArray()
        {
            var data = new byte[theStream.Length];
            theStream.Seek(0, SeekOrigin.Begin);
            theStream.ReadExactly(data, 0, (int)theStream.Length);

            return data;
        }
    }
}