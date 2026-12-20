// NOTE: このファイルはUnityとWPF双方から参照されていることに注意
#nullable enable
using System;
using System.IO.MemoryMappedFiles;
using System.Threading;
using System.Threading.Tasks;

namespace Baku.VMagicMirror.Mmf
{
    public partial class MemoryMappedFileConnector
    {
        // 基本的なreaderのデータ読み込みの流れ:
        // - MMFの冒頭から順にデータを読み込んでいく
        //   - チャンクの先頭1バイトが `0` 以外になるまで待つ → チャンクを読む → 読み込みindexを加算…を繰り返す
        // - 特に、チャンクの先頭バイトが `2` のチャンクを検出したら、indexを0に戻しつつ、MMFの冒頭1バイトを `0` にリセット
        public sealed class InternalReader
        {
#if UNITY_5_3_OR_NEWER
            // Unity の Mono では 1ms 間隔の空待ちで Timer-Scheduler の CPU 負荷が高くなる。
            private const int IdleReadDelayMilliseconds = 8;
#else
            private const int IdleReadDelayMilliseconds = 1;
#endif

            private readonly byte[] _readBuffer = new byte[MemoryMappedFileCapacity];
            private MemoryMappedFile? _file;
            private MemoryMappedViewAccessor? _accessor;

            private int _index = 0;

            public event Action<ReadOnlyMemory<byte>>? ReceiveCommand;
            public event Action<(ushort queryId, ReadOnlyMemory<byte> content)>? ReceiveQuery;
            public event Action<(ushort queryId, ReadOnlyMemory<byte> content)>? ReceiveQueryResponse;
            
            
            public async Task RunAsync(MemoryMappedFile file, CancellationToken token)
            {
                _file = file;
                _accessor = file.CreateViewAccessor();

                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        await ReadSingleMessageAsync(token).ConfigureAwait(false);
                    }
                }
                catch (NullReferenceException)
                {
                    //TODO: 歴史的経緯でNullRefを気にしているが、実は不要かも…？
                }
                finally
                {
                    _file?.Dispose();
                    _file = null;
                    _accessor?.Dispose();
                    _accessor = null;
                }
            }
            
            // NOTE: 1メッセージが複数データに分かれて送られる場合のデータ結合はこの関数の中でやる
            private async Task ReadSingleMessageAsync(CancellationToken token)
            {
                await WaitReadReadyAsync(token).ConfigureAwait(false);

                var isReply = false;
                ushort queryId = 0;
                var totalDataLength = 0;

                // メッセージのBody以外の情報はここで確定
                if (_accessor == null)
                {
                    return;
                }

                var accessorOffset = _index;
                isReply = _accessor.ReadByte(accessorOffset + 1) == MessageTypeResponse;
                queryId = _accessor.ReadUInt16(accessorOffset + 2);
                totalDataLength = _accessor.ReadInt32(accessorOffset + 4);

                // 使いまわし用のBufferより大きいデータが来そうな場合だけ別でallocする。このallocは滅多に起きない想定
                var messageBytes = _readBuffer;
                if (totalDataLength > messageBytes.Length)
                {
                    messageBytes = new byte[totalDataLength];
                }

                // メッセージの末尾まで読んでいく
                var offset = 0;
                while (true)
                {
                    // _accessor == nullの場合、メッセージがハンパであっても中断する(アプリ終了のはずなので)
                    if (_accessor == null)
                    {
                        return;
                    }

                    // NOTE:
                    // - チャンクの1~7byteは分割されたメッセージの2つ目以降でも同じ値が入っているので、コレ以降のループでは再読み込みしない
                    // - dataLengthがMMFの末尾からはみ出さないことはwriterが保証してるはずなので、わざわざ検証しない
                    var dataLength = _accessor.ReadInt32(_index + 8);
                    _accessor.ReadArray(_index + 12, messageBytes, offset, dataLength);
                    
                    _index += dataLength + MessageHeaderSize;

                    offset += dataLength;
                    if (offset >= totalDataLength)
                    {
                        break;
                    }
                    
                    // まだ続きがある: 次のデータチャンクを待つ
                    await WaitReadReadyAsync(token).ConfigureAwait(false);
                }

                // メッセージの末尾まで読むとココを通過して終了
                // NOTE: allocがもったいなく見えるかもしれないが、messageが消費されるのはメインスレッドであり、
                // messageの読み込みより前に次のデータ読み込みを行ってbufferが上書きされうるので、別で用意したほうが安全である
                var message = new byte[totalDataLength];
                Array.Copy(messageBytes, message, totalDataLength);
                HandleReceivedMessage(message, queryId, isReply);
            }

            private async Task WaitReadReadyAsync(CancellationToken token)
            {
                while (!token.IsCancellationRequested)
                {
                    if (_accessor == null)
                    {
                        return;
                    }

                    var state = _accessor.ReadByte(_index);

                    switch (state)
                    {
                        case MessageStateEmpty:
                            // 何もないので待つ: アプリ起動中の大体の時間はここを通過し続ける
                            await Task.Delay(IdleReadDelayMilliseconds, token).ConfigureAwait(false);
                            break;
                        case MessageStateDataExist:
                            // 単にデータを読めばいい状態になった
                            return;
                        case MessageStateRewind:
                            // readerがrewindフラグ(≒MMFのファイル末尾)まで到達した = readerもwriterもファイル冒頭に戻る
                            _accessor.Write(0, MessageStateEmpty);
                            _index = 0;
                            await Task.Delay(1, token).ConfigureAwait(false);
                            break;
                        default:
                            throw new InvalidOperationException("unsupported message state");
                    }
                }
            }
            
            private void HandleReceivedMessage(ReadOnlyMemory<byte> message, ushort queryId, bool isReply)
            {
                //3パターンある
                // - こちらが投げたQueryの返答が戻ってきた
                // - Commandを受け取った
                // - Queryを受け取った
                if (isReply)
                {
                    ReceiveQueryResponse?.Invoke((queryId, message));
                }
                else if (queryId == 0)
                {
                    ReceiveCommand?.Invoke(message);
                }
                else
                {
                    ReceiveQuery?.Invoke((queryId, message));
                }
            }
        }
    }
}