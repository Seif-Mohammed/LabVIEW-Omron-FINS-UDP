# Omron FINS/UDP for LabVIEW

Read and write Omron PLC memory through four LabVIEW VIs. Open the UDP client once, pass its reference through successive requests, and close it when the work is done.

**26.6 µs median per read and per write** in a Windows loopback benchmark of the bundled .NET driver. The test verified all 5,000 alternating Boolean write/read pairs. LabVIEW execution, a physical network and PLC processing are outside this measurement.

## Read and write performance

| Operation | Calls | Median | 95th percentile | 99th percentile |
| --- | ---: | ---: | ---: | ---: |
| WriteBool | 5,000 | 26.6 µs | 82.7 µs | 125.4 µs |
| ReadBool | 5,000 | 26.6 µs | 83.5 µs | 130.3 µs |

The client completed **10,000 sequential operations in 0.3848 seconds** (25,988 operations/s). Each write waited for an acknowledgement. Each read retrieved the bit from an in-memory UDP responder on 127.0.0.1. A mismatch fails the run.

[Recorded output](benchmark/results.txt) · [Benchmark source](benchmark/Loopback.cs) · [Run it locally](#reproduce-the-benchmark)

## What the VIs handle

| VI | How to use it | Benefit |
| --- | --- | --- |
| [Connect](LIB/Connect.vi) | Set IP, port, source and destination nodes, DA2 and receive timeout. Check the error cluster and IsOpened. | Configure one client outside the polling loop. |
| [Read](LIB/Read.vi) | Wire an address and Data Type. Convert the returned variant with Variant To Data. For strings, specify length in words. | Use the same connector for bits, numbers and strings. |
| [Write](LIB/Write.vi) | Wire a value matching the selected Data Type. Check error out before continuing. | The VI selects the typed driver method and handles variant conversion. |
| [Disconnect](LIB/Disconnect.vi) | Close the client and release the .NET reference during cleanup. | Give the application a single place to end the session. |

The shared [Data Type enum](LIB/Typedefs/Data_Type.ctl) covers **BOOL, INT16, UINT16, INT32, UINT32, INT64, UINT64, FLOAT32, FLOAT64 and STRING**. The VIs delegate FINS framing to NewLife.Omron. Wire the reference and error cluster through calls to preserve execution order.

## Try the queued LabVIEW example

Use Windows with LabVIEW 2026 and .NET Framework 4.8. Clone the repository or extract the full ZIP. Keep the DLLs in `LIB/net48`. Open [FINS-TCP.lvproj](FINS-TCP.lvproj) and select [Test_producerConsumer.vi](LIB/Test_producerConsumer.vi) under LIB. The project and library retain their original TCP filenames for LabVIEW linking. Connect.vi creates a **FinsUdpClient**.

> [!WARNING]
> The example contains a **write to W0.00**. Both addresses are block diagram constants. Use an isolated test target and confirm the bit is reserved for testing before issuing a write. Review the IP and node settings first. The separate Test.vi also contains a write.

1. Run the queued example. Select `init` in **element** and press **Enqueue Element**. Check the error cluster. Opening a UDP socket alone does not confirm PLC reachability.
2. Keep both data types at **BOOL**. Enqueue `read` and check **Read Value** and **Read_Time**.
3. On the reserved test bit, set **Boolean**, enqueue `write`, then enqueue `read` to verify the change. Restore the original bit value when finished.
4. Enqueue `close` before pressing **STOP**.

The event loop queues commands while a worker executes them in order. This keeps socket waits out of the UI event handler. The worker measures initialization, reads and writes separately. Its millisecond tick counter can display zero for a short call. For PLC measurements, time a batch and report the PLC model, payload, network, errors and sample count.

### Inside the worker

**Read case** · The timer brackets the VI call and the result goes to the variant indicator.

![LabVIEW read case with W0.00 input and Read_Time indicator](docs/read.png)

**Write case** · The Boolean control feeds Write.vi and the elapsed time goes to Write_Time.

![LabVIEW write case with Boolean input and Write_Time indicator](docs/write.png)

## Reproduce the benchmark

From the repository root in PowerShell on 64-bit Windows with .NET Framework 4.8 installed, run

```powershell
.\benchmark\run.ps1
```

The script compiles the C# harness with the Framework compiler and runs it beside the bundled assemblies. It uses the same synchronous ReadBool and WriteBool methods called by the VIs. The responder binds to a temporary loopback port and implements only the single test bit. No PLC is required.

The recorded run used an Intel Core i7-11800H, Windows build 26300 and NewLife.Omron 1.1.2026.1024. It excluded client setup and 100 warm-up pairs. Per-call timings use Stopwatch timestamps and nearest-rank percentiles. Throughput includes the readback checks. Results vary with scheduling and machine load.

[Third-party DLL versions and notices](THIRD-PARTY.md)
