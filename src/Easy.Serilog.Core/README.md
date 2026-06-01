# nuget包合集
## 1. Serilog配置
线上nuget引入 版本号随时更新
``` xml
<PackageReference Include="Easy.Serilog.Core" Version="2026.03.08" />
```
### 1.1 Serilog配置文件
#### 方式一(最简单直接引入，支持设置日志路径，忽略日志源，输出模板)
``` csharp
builder.Host.AddSerilogHost();
//里边三个参数可选 filePath, ignoredSources, outputTemplate,不设置就采用默认的
builder.Host.AddSerilogHost(filePath, ignoredSources, outputTemplate);

//添加DefaultIgnoredSources的静态方法，允许外部在不修改代码的情况下添加需要忽略的日志源(需要在AddSerilogHost之前调用)
SerilogHostBuilderExtensions.AddDefaultIgnoredSources("");
```
#### 方式二(官方Json配置方式)
``` csharp
builder.Host.AddSerilogHostJson(configuration);
```
#### 方式三(自定义Json配置方式)
``` json
  "SerilogOptions": {
    "MinimumLevel": "Information",
    "Override": {
      "Microsoft": "Warning",
      "System": "Warning"
    },
    "File": {
      "Path": "Serilog/log-.txt",
      "RollingInterval": "Day"
    },
    "Console": {
      "Enabled": true,
      "Minlevel": "Information",
      "Template": "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level}] {Message}{NewLine}{Exception}"
    },
    "Elasticsearch": {
      "Uri": "http://k8s.els.com",
      "IndexFormat": "test-dev-{0:yyyy.MM.dd}",
      "NumberOfShards": 2,
      "NumberOfReplicas": 1,
      "UserName": "elastic",
      "Password": "changeme"
    }
  }
```
``` csharp
builder.Host.AddSerilogHost(configuration);

app.UseSerilogSetup();
```