using System;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using vmPing.Configuration;
using vmPing.Properties;

namespace vmPing.Probes
{
    public partial class Probe
    {
        private async Task PerformTraceroute(CancellationToken cancellationToken)
        {
            IsActive = true;
            ClearHistory();
            Status = ProbeStatus.Tool;
            ToolStatus = string.Format(Strings.Probe_TraceRunning, 0);

            AddHistory("*** " + string.Format(Strings.Probe_StartTraceroute, GetDisplayName(Hostname)));
            if (await IsHostInvalid(Hostname, cancellationToken))
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    ToolStatus = string.Format(Strings.Probe_TraceStopped, 0);
                    AddHistory(string.Empty);
                    return;
                }

                ToolStatus = string.Format(Strings.Probe_TraceFailed, 0);
                AddHistory(string.Empty);
                StopProbe(ProbeStatus.Error);
                return;
            }
            AddHistory("");

            using (Ping ping = new Ping())
            {
                const int MaxHops = 30;
                const int Timeout = 2000;
                const string HopFormat = "{0,2}   {1,-15}   [{2} ms]";
                const string HopErrorFormat = "{0,2}   {1}";
                int ttl = 1;
                int hops = 0;
                bool isHostReached = false;
                bool hasFailed = false;
                Stopwatch timer = new Stopwatch();

                while (!cancellationToken.IsCancellationRequested && ttl <= MaxHops)
                {
                    try
                    {
                        timer.Restart();
                        PingReply reply = await ping.SendPingAsync(
                            hostNameOrAddress: Hostname,
                            timeout: Timeout,
                            buffer: ApplicationOptions.CreatePingData(Constants.DefaultPacketSize),
                            options: new PingOptions() { Ttl = ttl });
                        timer.Stop();

                        string address = string.Empty;
                        if (reply.Address != null)
                        {
                            address = reply.Address.ToString();
                        }

                        if (cancellationToken.IsCancellationRequested)
                        {
                            break;
                        }

                        if (reply.Status != IPStatus.TtlExpired && reply.Status != IPStatus.Success)
                        {
                            AddHistory(string.Format(HopErrorFormat, ttl, reply.Status));
                        }
                        else
                        {
                            AddHistory(string.Format(HopFormat, ttl, address, timer.ElapsedMilliseconds < 1 ? "<1" : timer.ElapsedMilliseconds.ToString()));
                        }

                        hops = ttl;
                        ToolStatus = string.Format(Strings.Probe_TraceRunning, hops);
                        if (reply.Status == IPStatus.Success)
                        {
                            isHostReached = true;
                            break;
                        }

                        ttl++;
                        await Task.Delay(100);
                    }
                    catch (Exception ex)
                    {
                        AddHistory(ex.Message);
                        hasFailed = true;
                        break;
                    }
                }

                // How the trace ended, shown in the status bar.
                if (cancellationToken.IsCancellationRequested)
                {
                    ToolStatus = string.Format(Strings.Probe_TraceStopped, hops);
                }
                else if (hasFailed)
                {
                    ToolStatus = string.Format(Strings.Probe_TraceFailed, hops);
                }
                else if (isHostReached)
                {
                    ToolStatus = string.Format(Strings.Probe_TraceComplete, hops);
                }
                else
                {
                    ToolStatus = string.Format(Strings.Probe_TraceNotReached, hops);
                }

                AddHistory(string.Empty);
                IsActive = false;
            }

        }
    }
}
