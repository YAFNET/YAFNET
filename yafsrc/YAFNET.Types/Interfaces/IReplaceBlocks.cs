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

namespace YAF.Types.Interfaces;

/// <summary>
/// Holds text blocks that are taken out of a text while the replace rules run (e.g. the content of a code block),
/// a placeholder stands in the text until the blocks are put back.
/// </summary>
public interface IReplaceBlocks
{
    /// <summary>
    /// Adds a text block.
    /// </summary>
    /// <param name="newItem">
    /// The text block.
    /// </param>
    /// <returns>
    /// The index of the block.
    /// </returns>
    int Add(string newItem);

    /// <summary>
    /// Gets the placeholder of a block, it is put in the text instead of the block.
    /// </summary>
    /// <param name="index">
    /// The index of the block.
    /// </param>
    /// <returns>
    /// The placeholder.
    /// </returns>
    string Get(int index);
}