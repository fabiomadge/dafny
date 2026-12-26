#nullable disable
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace DafnyLang {
  public class Verbatim : StringWriter, ICanRender {
    public void Render(TextWriter writer, int indentation, WriterState writerState, Queue<FileSyntax> files, int indentSize = 2) {
      writer.Write(ToString());
    }
  }
}