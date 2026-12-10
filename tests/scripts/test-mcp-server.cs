#!/usr/bin/env -S dotnet --

#region Purpose
// Standalone integration test that spawns the MCP server as a process and exercises it over stdio, without
// the Jaribu runner or a reference to the MCP project.
#endregion

#region Design
// The script ends the server by closing its stdin, which signals exit per the MCP spec, then waits two seconds
// and kills the process if it is still running.
// A successful initialize is the pass condition; an empty tools list does not stop the script from trying list_examples.
// Long tool output is truncated for readability and only the text content is printed.
#endregion

using System.Diagnostics;
using System.Text.Json;
using static System.Console;

WriteLine("Testing TimeWarp.Nuru.Mcp Server...\n");

string mcpPath = Path.GetFullPath(Path.Combine("..", "..", "Source", "TimeWarp.Nuru.Mcp"));
WriteLine($"Starting MCP server from: {mcpPath}");

ProcessStartInfo psiProcessStartInfo = new()
{
  FileName = "dotnet",
  Arguments = $"run --project \"{mcpPath}\" -c Release",
  RedirectStandardInput = true,
  RedirectStandardOutput = true,
  RedirectStandardError = true,
  UseShellExecute = false,
  CreateNoWindow = true
};

using Process? process = Process.Start(psiProcessStartInfo);
if (process is null)
{
  WriteLine("❌ Failed to start MCP server");
  return 1;
}

try
{
  await Task.Delay(1000);

  WriteLine("Sending initialize request...");

  string initRequest = """
  {"jsonrpc":"2.0","method":"initialize","params":{"protocolVersion":"1.0.0","clientInfo":{"name":"test-client","version":"1.0.0"}},"id":1}
  """;

  await process.StandardInput.WriteLineAsync(initRequest);
  await process.StandardInput.FlushAsync();

  string? response = null;
  using (CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromSeconds(5)))
  {
    Task<string?> readTask = Task.Run(() => process.StandardOutput.ReadLineAsync());

    try
    {
      response = await readTask.WaitAsync(cancellationTokenSource.Token);
    }
    catch (OperationCanceledException)
    {
      WriteLine("⚠️ Timeout waiting for response");
    }
  }

  if (response is not null)
  {
    WriteLine("\n✅ Got response from server!");
    WriteLine("\nResponse (raw):");
    WriteLine(response);

    try
    {
      JsonDocument jsonDocument = JsonDocument.Parse(response);

      if (jsonDocument.RootElement.TryGetProperty("result", out JsonElement result))
      {
        WriteLine("\n✅ Server initialized successfully!");

        WriteLine("\n" + new string('-', 50));
        WriteLine("\nTest 2: Listing available tools...");

        string listToolsRequest = """
                {"jsonrpc":"2.0","method":"tools/list","id":2}
                """;

        await process.StandardInput.WriteLineAsync(listToolsRequest);
        await process.StandardInput.FlushAsync();

        using (CancellationTokenSource toolCancellationTokenSource = new(TimeSpan.FromSeconds(5)))
        {
          Task<string?> toolReadTask = Task.Run(() => process.StandardOutput.ReadLineAsync());

          try
          {
            string? toolResponse = await toolReadTask.WaitAsync(toolCancellationTokenSource.Token);
            if (toolResponse is not null)
            {
              WriteLine("\n✅ Got tools/list response!");
              WriteLine("\nTools List Response:");
              WriteLine(toolResponse);

              WriteLine("\n" + new string('-', 50));
              WriteLine("\nTest 3: Calling list_examples tool...");

              string listExamplesRequest = """
                        {"jsonrpc":"2.0","method":"tools/call","params":{"name":"list_examples","arguments":{}},"id":3}
                        """;

              await process.StandardInput.WriteLineAsync(listExamplesRequest);
              await process.StandardInput.FlushAsync();

              using (CancellationTokenSource listCancellationTokenSource = new(TimeSpan.FromSeconds(5)))
              {
                Task<string?> listReadTask = Task.Run(() => process.StandardOutput.ReadLineAsync());

                try
                {
                  string? listResponse = await listReadTask.WaitAsync(listCancellationTokenSource.Token);
                  if (listResponse is not null)
                  {
                    WriteLine("\n✅ Got list_examples response!");
                    WriteLine("\nList Examples Response (truncated):");
                    if (listResponse.Length > 200)
                      WriteLine(string.Concat(listResponse.AsSpan(0, 200), "..."));
                    else
                      WriteLine(listResponse);
                  }
                }
                catch (OperationCanceledException)
                {
                  WriteLine("⚠️ Timeout waiting for list examples response");
                }
              }

              WriteLine("\n" + new string('-', 50));
              WriteLine("\nTest 4: Getting 'basic' example...");

              string getExampleRequest = """
                        {"jsonrpc":"2.0","method":"tools/call","params":{"name":"get_example","arguments":{"name":"basic"}},"id":4}
                        """;

              await process.StandardInput.WriteLineAsync(getExampleRequest);
              await process.StandardInput.FlushAsync();

              using (CancellationTokenSource getCancellationTokenSource = new(TimeSpan.FromSeconds(5)))
              {
                Task<string?> getReadTask = Task.Run(() => process.StandardOutput.ReadLineAsync());

                try
                {
                  string? getResponse = await getReadTask.WaitAsync(getCancellationTokenSource.Token);
                  if (getResponse is not null)
                  {
                    WriteLine("\n✅ Got get_example response!");
                    WriteLine("\nGet Example Response (truncated):");
                    if (getResponse.Length > 300)
                      WriteLine(string.Concat(getResponse.AsSpan(0, 300), "..."));
                    else
                      WriteLine(getResponse);
                  }
                }
                catch (OperationCanceledException)
                {
                  WriteLine("⚠️ Timeout waiting for get example response");
                }
              }

              WriteLine("\n" + new string('-', 50));
              WriteLine("\nTest 5: Checking cache status...");

              string cacheStatusRequest = """
                        {"jsonrpc":"2.0","method":"tools/call","params":{"name":"cache_status","arguments":{}},"id":5}
                        """;

              await process.StandardInput.WriteLineAsync(cacheStatusRequest);
              await process.StandardInput.FlushAsync();

              using (CancellationTokenSource statusCancellationTokenSource = new(TimeSpan.FromSeconds(5)))
              {
                Task<string?> statusReadTask = Task.Run(() => process.StandardOutput.ReadLineAsync());

                try
                {
                  string? statusResponse = await statusReadTask.WaitAsync(statusCancellationTokenSource.Token);
                  if (statusResponse is not null)
                  {
                    WriteLine("\n✅ Got cache_status response!");
                    WriteLine("\nCache Status Response:");
                    try
                    {
                      JsonDocument statusJsonDocument = JsonDocument.Parse(statusResponse);
                      if (statusJsonDocument.RootElement.TryGetProperty("result", out JsonElement statusResult) &&
                          statusResult.TryGetProperty("content", out JsonElement statusContent))
                      {
                        foreach (JsonElement item in statusContent.EnumerateArray())
                        {
                          if (item.TryGetProperty("text", out JsonElement text))
                          {
                            WriteLine(text.GetString());
                          }
                        }
                      }
                    }
                    catch
                    {
                      WriteLine(statusResponse);
                    }
                  }
                }
                catch (OperationCanceledException)
                {
                  WriteLine("⚠️ Timeout waiting for cache status response");
                }
              }

              WriteLine("\n" + new string('-', 50));
              WriteLine("\nTest 6: Clearing cache...");

              string clearCacheRequest = """
                        {"jsonrpc":"2.0","method":"tools/call","params":{"name":"clear_cache","arguments":{}},"id":6}
                        """;

              await process.StandardInput.WriteLineAsync(clearCacheRequest);
              await process.StandardInput.FlushAsync();

              using (CancellationTokenSource clearCancellationTokenSource = new(TimeSpan.FromSeconds(5)))
              {
                Task<string?> clearReadTask = Task.Run(() => process.StandardOutput.ReadLineAsync());

                try
                {
                  string? clearResponse = await clearReadTask.WaitAsync(clearCancellationTokenSource.Token);
                  if (clearResponse is not null)
                  {
                    WriteLine("\n✅ Got clear_cache response!");
                    WriteLine("\nClear Cache Response:");
                    try
                    {
                      JsonDocument clearJsonDocument = JsonDocument.Parse(clearResponse);
                      if (clearJsonDocument.RootElement.TryGetProperty("result", out JsonElement clearResult) &&
                          clearResult.TryGetProperty("content", out JsonElement clearContent))
                      {
                        foreach (JsonElement item in clearContent.EnumerateArray())
                        {
                          if (item.TryGetProperty("text", out JsonElement text))
                          {
                            WriteLine(text.GetString());
                          }
                        }
                      }
                    }
                    catch
                    {
                      WriteLine(clearResponse);
                    }
                  }
                }
                catch (OperationCanceledException)
                {
                  WriteLine("⚠️ Timeout waiting for clear cache response");
                }
              }
            }
          }
          catch (OperationCanceledException)
          {
            WriteLine("⚠️ Timeout waiting for tool response");
          }
        }
      }
    }
    catch (Exception exception)
    {
      WriteLine($"⚠️ Could not parse response as JSON: {exception.Message}");
    }
  }
  else
  {
    WriteLine("❌ No response received from server");

    string errorOutput = await process.StandardError.ReadToEndAsync();
    if (!string.IsNullOrEmpty(errorOutput))
    {
      WriteLine("\nError output:");
      WriteLine(errorOutput);
    }
  }
}
finally
{
  WriteLine("\n" + new string('=', 50));
  WriteLine("Shutting down MCP server...");

  if (!process.HasExited)
  {
    try
    {
      process.StandardInput.Close();

      Task exitTask = process.WaitForExitAsync();
      if (await Task.WhenAny(exitTask, Task.Delay(2000)) == exitTask)
      {
        WriteLine("✅ Server exited after stdin closed");
      }
      else
      {
        WriteLine("⚠️ Server didn't exit, forcing shutdown...");
        process.Kill();
        await process.WaitForExitAsync();
      }
    }
    catch
    {
      process.Kill();
      await process.WaitForExitAsync();
    }
  }

  WriteLine("✅ Test complete!");
}

WriteLine("\nIf the tests passed, you can configure Claude with:");
WriteLine($@"{{
  ""servers"": {{
    ""timewarp-nuru"": {{
      ""type"": ""stdio"",
      ""command"": ""dotnet"",
      ""args"": [
        ""run"",
        ""--project"",
        ""{mcpPath}""
      ]
    }}
  }}
}}");

return 0;
