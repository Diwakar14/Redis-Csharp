using System.Text;

namespace Redis
{
    public class KeyValueStore
    {
        private readonly Dictionary<string, string> _keyValueStore = new();
        private readonly ReaderWriterLockSlim _readerWriterLockSlim = new();
        private readonly string _walPath = "wal.log";
        private StreamWriter? _writer;

        public KeyValueStore()
        {
            RecoverFromWAL(); 

            var fileStream = new FileStream(_walPath, FileMode.Append, FileAccess.Write, FileShare.Read);
            _writer = new StreamWriter(fileStream, Encoding.UTF8) { AutoFlush = true };
        }

        public string? Get(string key)
        {
            try
            {
                _readerWriterLockSlim.EnterReadLock();
                return _keyValueStore.TryGetValue(key, out var value) ? value : null;
            }
            finally 
            {
                _readerWriterLockSlim?.ExitReadLock();
            }
        }

        public void Set(string key, string value)
        {
            try
            {
                _readerWriterLockSlim.EnterWriteLock();
                _writer?.WriteLine($"SET,{key},{value}");

                _keyValueStore[key] = value;
            }
            finally 
            {
                _readerWriterLockSlim.ExitWriteLock();  
            }
        }

        /// <summary>
        /// Recover from Write Ahead Logs
        /// </summary>
        public void RecoverFromWAL()
        {
            if (!File.Exists(_walPath)) return;

            Console.WriteLine("WAL file found. Recovering...");
            int processsing = 0;

            foreach (var line in File.ReadLines(_walPath))
            {
                var parts = line.Split(',');
                if(parts.Length == 3 &&  parts[0] == "SET")
                {
                    _keyValueStore[parts[1]] = parts[2];
                    processsing++;
                }
            }

            Console.WriteLine($"Recovery Completed. Processed {processsing} files.");
        }
    }
}
