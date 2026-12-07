namespace ChessEngine.Cli.Infrastructure;

public class Repl
{
    private List<string> outputBuffer = [];
    private string lastInput = "";
    
    protected bool Running { get; set; } = false;

    protected virtual void OnStart() { }
    protected virtual void OnQuit() { }

    public void Start()
    {
        Running = true;
        OnStart();
        while (Running)
        {
            Console.Clear();
            PersistentDisplay();
            OnRun();
            ShowOutput();
            Read();
            Evaluate(lastInput);
        }
        
        Console.Clear();
        PersistentDisplay();
        OnQuit();
    }

    protected virtual void OnRun() { }

    protected virtual void PersistentDisplay() { }
    protected virtual void Evaluate(string input) { }

    protected virtual string Prompt() { return ""; }
    protected void Read()
        => lastInput = Prompt();

    protected void WriteLine(string msg)
        => outputBuffer.Add(msg);
    
    protected void ShowOutput()
    {
        foreach (var line in outputBuffer)
            Console.WriteLine(line);
        outputBuffer.Clear();
    }
    
    protected void Getch()
    {
        Console.Write("Press any key continue...");
        Console.ReadKey();
    }
}