namespace Core
{
    /// <summary>
    /// Rola: co mówi wskazówka o położeniu celu (Clue.Value).
    /// Ring: krąg, w którym leży (sektor na dwóch kręgach pasuje do obu). Distance: ile ścian od punktu odniesienia, bez względu
    /// na przejścia. Side: w którą stronę od punktu orientacyjnego jest bliżej, 1 zgodnie z ruchem zegara, -1 przeciwnie.
    /// </summary>
    public enum ClueKind
    {
        Ring,
        Distance,
        Side
    }
}
