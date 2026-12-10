import { dotnet } from './_framework/dotnet.js';
const runtime = await dotnet.create();
const { EchoCheck } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
export default EchoCheck;
