namespace ChessEngine.Cli.Core;

public class Repl
{
    private List<string> outputBuffer = [];
    private string lastInput = "";
    
    protected bool Running { get; set; } = false;

    public void Start()
    {
        Running = true;
        while (Running)
        {
            PersistentDisplay();
            Read();
            Evaluate(lastInput);
        }
    }

    protected virtual void PersistentDisplay() { }
    protected virtual void Evaluate(string input) { }

    protected virtual string Prompt() { return ""; }
    protected virtual void Read()
        => lastInput = Prompt();

    protected void WriteLine(string msg)
        => outputBuffer.Add(msg);
    
    protected void ShowOutput()
    {
        foreach (var line in outputBuffer)
            Console.WriteLine(line);
    }
}