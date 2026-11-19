using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using vmPing.Properties;

namespace vmPing.Probes
{
    public partial class Probe
    {
        private async Task PerformDnsLookup(CancellationToken cancellationToken)
        {
            IsActive = true;
            ClearHistory();
            Status = ProbeStatus.Tool;
            ToolStatus = Strings.Probe_DnsRunning;

            try
            {
                AddHistory("*** " + string.Format(Strings.Probe_StartDnsLookup, GetDisplayName(Hostname)) + Environment.NewLine);
                switch (Uri.CheckHostName(Hostname))
                {
                    case UriHostNameType.IPv4:
                    case UriHostNameType.IPv6:
                        IPHostEntry host = await Dns.GetHostEntryAsync(Hostname);
                        cancellationToken.ThrowIfCancellationRequested();
                        if (host != null)
                        {
                            AddHistory($"    {host.HostName}");
                        }

                        break;
                    case UriHostNameType.Dns:
                        IPAddress[] ipAddresses = await Dns.GetHostAddressesAsync(Hostname);
                        cancellationToken.ThrowIfCancellationRequested();
                        foreach (IPAddress ip in ipAddresses)
                        {
                            AddHistory($"    {ip}");
                        }

                        break;
                    default:
                        throw new Exception();
                }

                ToolStatus = Strings.Probe_DnsResolved;
            }
            catch
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    ToolStatus = Strings.Probe_DnsStopped;
                }
                else
                {
                    // The error goes in the output. The status bar only says the lookup failed.
                    AddHistory(Strings.Probe_UnableToResolve);
                    ToolStatus = Strings.Probe_DnsFailed;
                }
            }
            finally
            {
                AddHistory(string.Empty);
                IsActive = false;
            }
        }
    }
}
