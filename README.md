# DotCast
.net AudioBook server

[AI library management through MCP](docs/library-mcp.md)

By default folders containg audio files are expected to be if folder ./files .
AudioBook name is retrieved from the folder name.

## Monitoring

Probe `/health` for application availability. The response is available without signing in.

To send structured application logs and logged exceptions to Gotcha, set the following variables on the DotCast container.

```dotenv
OTEL_EXPORTER_OTLP_ENDPOINT=https://gotcha.example.com
OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf
OTEL_EXPORTER_OTLP_HEADERS=Authorization=Bearer%20YOUR_INGEST_KEY
OTEL_SERVICE_NAME=dotcast
```

Use the Gotcha server ingest key in the deployment environment. The endpoint is the HTTPS base URL. Leave the endpoint empty to disable export. [Gotcha OTLP ingestion](https://getgotcha.ru/en/docs/logs/#otlp-post-v1logs)

Remove any old `Seq__Url` and `Seq__ApiKey` settings from the container environment when switching exporters.
