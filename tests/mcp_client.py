"""Exercise a compiled stdio server with the official MCP client (test dependency only)."""
import asyncio
from pathlib import Path
import os
import sys
import json

from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client

async def check(executable, allow, run):
    args = ['--allow-benchmark'] if allow else []
    env = dict(os.environ)
    p = StdioServerParameters(command=str(Path(executable).resolve()), args=args, env=env)
    async with stdio_client(p) as (reader, writer):
        async with ClientSession(reader, writer) as session:
            info = await session.initialize()
            assert info.serverInfo.name == 'gpu-keybench'
            tools = await session.list_tools()
            names = {x.name for x in tools.tools}
            expected = {'gpu_status', 'latest_results'}
            if allow:
                expected.add('run_benchmark')
            assert names == expected
            print("available", sorted(names), flush=True)
            for n in ['gpu_status', 'latest_results'] + (['run_benchmark'] if run and allow else []):
                reply = await session.call_tool(n, arguments={})
                assert not reply.isError, str(reply.content)
                data = json.loads(reply.content[0].text)
                assert data == reply.structuredContent
                print(n, json.dumps(data, ensure_ascii=True), flush=True)
                if n=='run_benchmark':
                    again=await session.call_tool('latest_results',arguments={})
                    assert again.structuredContent['rows']==data['rows']
                    assert data['rows'][0]['current']>0

if __name__=='__main__':
    if len(sys.argv)<2:
        raise SystemExit("Provide the server executable. Add --test-gpu to request one benchmark.")
    for enabled in [False, True]:
        asyncio.run(check(sys.argv[1],enabled,'--test-gpu' in sys.argv[2:]))
