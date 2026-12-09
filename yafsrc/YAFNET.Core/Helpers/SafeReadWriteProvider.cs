namespace YAF.Core.Helpers;

using System;
using System.Threading;

/// <summary>
/// A thread safe holder of an instance that is created on first use (reads and writes use a reader writer lock).
/// </summary>
/// <typeparam name="T">
/// The type of the instance.
/// </typeparam>
public class SafeReadWriteProvider<T> : IReadWriteProvider<T>
    where T : class
{
    private readonly Func<T> _create;

    private readonly ReaderWriterLockSlim _slimLock = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="SafeReadWriteProvider{T}"/> class.
    /// </summary>
    /// <param name="create">
    /// The function that creates the instance when it is read and not set yet.
    /// </param>
    public SafeReadWriteProvider(Func<T> create)
    {
        this._create = create;
    }

    /// <summary>
    /// Gets or sets the instance. Reading it creates the instance if it is not set yet.
    /// </summary>
    /// <value>The instance.</value>
    public T Instance
    {
        get
        {
            T returnInstance;

            this._slimLock.EnterUpgradeableReadLock();
            try
            {
                returnInstance = field;
                if (returnInstance == null)
                {
                    returnInstance = this._create();

                    // call this setter...
                    this.Instance = returnInstance;
                }
            }
            finally
            {
                this._slimLock.ExitUpgradeableReadLock();
            }

            return returnInstance;
        }

        set
        {
            this._slimLock.EnterWriteLock();

            try
            {
                field = value;
            }
            finally
            {
                this._slimLock.ExitWriteLock();
            }
        }
    }
}