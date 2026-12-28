// 서버에 보낼 POST 요청의 주소, 본문, 처리 방식을 묶는다.
public readonly struct PostRequest
{
    public string Path { get; }
    public string JsonBody { get; }

    // null이면 처리 방식을 보내지 않아 서버 기본값을 따른다.
    public string PreferHeader { get; }

    public PostRequest(string path, string jsonBody, string preferHeader = null)
    {
        Path = path;
        JsonBody = jsonBody;
        PreferHeader = preferHeader;
    }
}
