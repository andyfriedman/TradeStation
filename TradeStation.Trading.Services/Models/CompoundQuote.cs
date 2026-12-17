using System;
using TradeStation.WebApi.Client.Models;

namespace TradeStation.Trading.Services.Models
{
    public class CompoundQuote
    {
        public string Symbol
        {
            get { return Active.Symbol; }
        }

        public string UnderlyingSymbol
        {
            get { return Underlying.Symbol; }
        }

        // represents the "working" quote, what's actually trading
        public QuoteResponse Active { get; private set; }

        // in the case of options, this quote represents the underlying stock. with stocks and futures, Active and Underlying will be the same quote
        public QuoteResponse Underlying { get; private set; } 

        // this constructor should be used for equities and futures
        public CompoundQuote(QuoteResponse activeQuote)
        {
            if (activeQuote is null)
            {
                throw new ArgumentNullException(nameof(activeQuote));
            }

            Active = Underlying = activeQuote;
        }

        // this constructor can be used for any asset but was intended for options
        public CompoundQuote(QuoteResponse activeQuote, QuoteResponse underlyingQuote)
        {
            if (activeQuote is null)
            {
                throw new ArgumentNullException(nameof(activeQuote));
            }
            if (underlyingQuote is null)
            {
                throw new ArgumentNullException(nameof(underlyingQuote));
            }

            Active = activeQuote;
            Underlying = underlyingQuote;
        }
    }
}
