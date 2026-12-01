using System;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Threading;

namespace _4DOF
{
    /// <summary>
    /// Отправляет телеметрию в приложение X-DOF через общую память Windows.
    ///
    /// Каждые <see cref="SendIntervalMs"/> миллисекунд фоновый поток записывает
    /// шесть чисел double из <see cref="Data"/> в MemoryMappedFile с именем
    /// <see cref="MapName"/>. X-DOF и эмулятор платформы читают этот же блок.
    ///
    /// Формат совпадает с пакетом 2DOF, поэтому в сцене должен работать только
    /// ОДИН отправитель: два отправителя будут перетирать данные друг друга,
    /// и платформа начнёт дёргаться между ними.
    /// </summary>
    public sealed class MotionTelemetrySender : IDisposable
    {
        /// <summary>Имя общей памяти. Должно совпадать с ключом в X-DOF.</summary>
        public const string MapName = "2DOFMemoryDataGrabber";

        /// <summary>Период отправки, мс.</summary>
        public const int SendIntervalMs = 20;

        /// <summary>Данные, которые уходят на платформу.</summary>
        public MotionTelemetryData Data { get; } = new MotionTelemetryData();

        /// <summary>Идёт ли отправка.</summary>
        public bool IsSending => _thread?.IsAlive == true;

        private readonly ManualResetEventSlim _stop = new ManualResetEventSlim(true);
        private readonly object _statusLock = new object();
        private readonly double[] _lastChannels = new double[MotionTelemetryData.ChannelCount];
        private Thread _thread;
        private long _writes;
        private long _lastWrite;
        private string _error;

        // возвращаем снимок последней успешной записи и состояние отправителя
        public (long Writes, double Age, string Error) ReadStatus(double[] channels)
        {
            lock (_statusLock)
            {
                Array.Copy(_lastChannels, channels, MotionTelemetryData.ChannelCount);
                double age = (Stopwatch.GetTimestamp() - _lastWrite) / (double)Stopwatch.Frequency;
                return (_writes, age, _error);
            }
        }

        /// <summary>Запускает фоновую отправку. Повторный вызов ничего не делает.</summary>
        public void Start()
        {
            if (IsSending)
            {
                return;
            }

            lock (_statusLock)
            {
                _writes = 0;
                _error = null;
            }
            _stop.Reset();
            _thread = new Thread(Loop) { IsBackground = true, Name = "4DOF telemetry sender" };
            _thread.Start();
        }

        /// <summary>
        /// Останавливает отправку. Перед остановкой в память записываются нули,
        /// чтобы платформа плавно ушла в нейтраль, а не застыла в наклоне.
        /// </summary>
        public void Stop()
        {
            _stop.Set();
            _thread?.Join(SendIntervalMs * 10);
        }

        public void Dispose() => Stop();

        private void Loop()
        {
            var buffer = new double[MotionTelemetryData.ChannelCount];
            while (!_stop.IsSet)
            {
                try
                {
                    WriteTelemetry(buffer);
                }
                catch (Exception error)
                {
                    // показываем причину сбоя и даём Windows время освободить канал
                    lock (_statusLock)
                        _error = $"{error.GetType().Name}: {error.Message}";
                    _stop.Wait(1000);
                }
            }
        }

        private void WriteTelemetry(double[] buffer)
        {
            var size = sizeof(double) * MotionTelemetryData.ChannelCount;

            using var file = MemoryMappedFile.CreateOrOpen(MapName, size);
            using var accessor = file.CreateViewAccessor(0, size);

            while (!_stop.IsSet)
            {
                Data.CopyTo(buffer);
                Write(accessor, buffer);
                _stop.Wait(SendIntervalMs);
            }

            Array.Clear(buffer, 0, buffer.Length);
            Write(accessor, buffer);
            accessor.Flush();
        }

        private void Write(MemoryMappedViewAccessor accessor, double[] buffer)
        {
            accessor.WriteArray(0, buffer, 0, buffer.Length);
            lock (_statusLock)
            {
                Array.Copy(buffer, _lastChannels, buffer.Length);
                _lastWrite = Stopwatch.GetTimestamp();
                _writes++;
                _error = null;
            }
        }
    }
}
