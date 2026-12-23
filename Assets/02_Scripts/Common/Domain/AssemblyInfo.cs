using System.Runtime.CompilerServices;

// 화면이 불러서는 안 되는 Domain의 명령은 internal이다. Manager와 시험에만 보인다.
[assembly: InternalsVisibleTo("Game.Manager")]
[assembly: InternalsVisibleTo("Game.Tests.EditMode")]
[assembly: InternalsVisibleTo("Game.Infrastructure.Tests.EditMode")]
