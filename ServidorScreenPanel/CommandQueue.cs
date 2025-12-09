using System;
using System.Collections.Generic;
using System.Threading;

namespace ServidorScreenPanel
{
    /// <summary>
    /// Comando na fila
    /// </summary>
    public class QueuedCommand
    {
        public string Type { get; set; }
        public string Payload { get; set; }
        public DateTime QueuedAt { get; set; }

        public QueuedCommand(string type, string payload)
        {
            Type = type;
            Payload = payload;
            QueuedAt = DateTime.Now;
        }
    }

    /// <summary>
    /// Fila de comandos com anti-flooding e throttling
    /// Baseado em TListaComandos do Delphi
    /// </summary>
    public class CommandQueue
    {
        private readonly Queue<QueuedCommand> _queue = new Queue<QueuedCommand>();
        private readonly object _lock = new object();
        private readonly int _maxQueueSize;

        // Throttling para mouse move
        private DateTime _lastMouseMove = DateTime.MinValue;
        private const int MOUSE_MOVE_THROTTLE_MS = 50; // 20 FPS máximo

        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _queue.Count;
                }
            }
        }

        public CommandQueue(int maxSize = 100)
        {
            _maxQueueSize = maxSize;
        }

        /// <summary>
        /// Adiciona comando na fila com throttling
        /// </summary>
        public bool Enqueue(string type, string payload)
        {
            lock (_lock)
            {
                // Throttling de MOUSE_MOVE
                if (type == "MOUSE_MOVE")
                {
                    var now = DateTime.Now;
                    if ((now - _lastMouseMove).TotalMilliseconds < MOUSE_MOVE_THROTTLE_MS)
                    {
                        // Substituir último MOUSE_MOVE se ainda estiver na fila
                        if (_queue.Count > 0)
                        {
                            var items = _queue.ToArray();
                            for (int i = items.Length - 1; i >= 0; i--)
                            {
                                if (items[i].Type == "MOUSE_MOVE")
                                {
                                    // Remover fila, atualizar último comando, re-adicionar
                                    var newQueue = new Queue<QueuedCommand>();
                                    for (int j = 0; j < items.Length; j++)
                                    {
                                        if (j == i)
                                        {
                                            newQueue.Enqueue(new QueuedCommand(type, payload));
                                        }
                                        else
                                        {
                                            newQueue.Enqueue(items[j]);
                                        }
                                    }
                                    _queue.Clear();
                                    foreach (var cmd in newQueue)
                                        _queue.Enqueue(cmd);

                                    _lastMouseMove = now;
                                    return true;
                                }
                            }
                        }
                    }
                    _lastMouseMove = now;
                }

                // Anti-flooding: limite de fila
                if (_queue.Count >= _maxQueueSize)
                {
                    Console.WriteLine($"[COMMAND-QUEUE] Fila cheia ({_maxQueueSize}), descartando comando: {type}");
                    return false;
                }

                _queue.Enqueue(new QueuedCommand(type, payload));
                return true;
            }
        }

        /// <summary>
        /// Remove e retorna próximo comando
        /// </summary>
        public QueuedCommand Dequeue()
        {
            lock (_lock)
            {
                if (_queue.Count == 0)
                    return null;

                return _queue.Dequeue();
            }
        }

        /// <summary>
        /// Espia próximo comando sem remover
        /// </summary>
        public QueuedCommand Peek()
        {
            lock (_lock)
            {
                if (_queue.Count == 0)
                    return null;

                return _queue.Peek();
            }
        }

        /// <summary>
        /// Limpa fila
        /// </summary>
        public void Clear()
        {
            lock (_lock)
            {
                _queue.Clear();
            }
        }

        /// <summary>
        /// Remove comandos antigos (mais de X segundos)
        /// </summary>
        public int RemoveStaleCommands(int maxAgeSeconds = 5)
        {
            lock (_lock)
            {
                var now = DateTime.Now;
                var validCommands = new Queue<QueuedCommand>();
                int removed = 0;

                while (_queue.Count > 0)
                {
                    var cmd = _queue.Dequeue();
                    if ((now - cmd.QueuedAt).TotalSeconds < maxAgeSeconds)
                    {
                        validCommands.Enqueue(cmd);
                    }
                    else
                    {
                        removed++;
                    }
                }

                _queue.Clear();
                foreach (var cmd in validCommands)
                {
                    _queue.Enqueue(cmd);
                }

                if (removed > 0)
                {
                    Console.WriteLine($"[COMMAND-QUEUE] Removidos {removed} comandos antigos");
                }

                return removed;
            }
        }
    }
}
