using UnityEngine;
using Core;

namespace UI
{
    public class UnityLogSink : ILogSink
    {
        public void Log(string message)
        {
            Debug.Log(message);
        }
    }
}
