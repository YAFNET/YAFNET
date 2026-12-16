// ***********************************************************************
// <copyright file="IOrmLiteTypedValueReader.cs" company="ServiceStack, Inc.">
//     Copyright (c) ServiceStack, Inc. All Rights Reserved.
// </copyright>
// <summary>Fork for YetAnotherForum.NET, Licensed under the Apache License, Version 2.0</summary>
// ***********************************************************************

namespace ServiceStack.OrmLite.Converters;

using System;
using System.Data;

/// <summary>
/// A converter whose values the compiled row reader of OrmLite can read typed, without boxing them:
/// <see cref="ReadValue"/> gives the value that FromDbValue(fieldType, GetValue(reader, columnIndex, null)) gives
/// for a column that isn't NULL. The row reader checks the column for NULL before, except for a non-nullable field,
/// where ReadValue must throw for a NULL (the row is then read again by the converter, with all checks).
/// It is used only while no subclass overrides GetValue() or FromDbValue() of the class that implements ReadValue.
/// </summary>
/// <typeparam name="T">The type of the field.</typeparam>
public interface IOrmLiteTypedValueReader<T>
{
    /// <summary>
    /// Whether <see cref="ReadValue"/> can read a column of this type (<see cref="IDataRecord.GetFieldType"/>).
    /// </summary>
    /// <param name="columnType">The type of the column.</param>
    /// <returns><c>true</c> if the column can be read typed.</returns>
    bool CanRead(Type columnType);

    /// <summary>
    /// Reads the value of a column that isn't NULL.
    /// </summary>
    /// <param name="reader">The reader.</param>
    /// <param name="columnIndex">The index of the column.</param>
    /// <returns>The value of the field.</returns>
    T ReadValue(IDataReader reader, int columnIndex);
}
