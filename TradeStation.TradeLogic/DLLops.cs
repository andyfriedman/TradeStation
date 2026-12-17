using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using TradeStation.WebApi.Common.Extensions;

namespace TradeStation.TradeLogic
{
    public class DLLops
    {
        private const long MaxBarCount = 80000;

#if PARALLEL
        private string _previousSymbol = "none";
        private int _dllCallCount;
        private string _memo = string.Empty;
        private bool _gotParams, _diagTablesReady, _skipBoundaries, _belowMax = true;

        private DataRow _tableIterRow, _barCaptureRow;
        private DataTable _barCaptureTable, _iterTable, _tradeMgmtTable = new DataTable();

        private double _stdDev, _basis = 0, _gainOrLoss = 0, _deltaDeviations, _deltaThreshold = 0, _bailFactor = 0, _exitFactor = 0;
        private long _positionQuant = 0, _lookBack = 0, _sliceSize = 0, _lookAhead = 0, _percentile = 0, _buyEvents = 0, _selEvents = 0,
            _lossPause = 0, _blockConsecutive = 0, _afterLossPause = 0, _suspension = 0, _ratioBuySel = 0, _maxPositions = 0, _tradeQty = 1, _ix = 0, _dataSetIndex = 0;

        private long[] _tSix = new long[MaxBarCount], _arTSix_i = new long[MaxBarCount], _arInner = new long[MaxBarCount], _schedTrades = new long[MaxBarCount + 256]; /* 256=arbitrary max value for lookahead */
        private double[,] _base2DArray = new double[64, 4], _roam2DArray = new double[64, 4]; /* arbitrary upper limit that has to be >= slice size */
        private double[] _ope = new double[MaxBarCount], _hi = new double[MaxBarCount], _lo = new double[MaxBarCount], _clos = new double[MaxBarCount],
            _baseArray = new double[1], _roamArray = new double[1], _arEucDist = new double[MaxBarCount], _arRoamDelta = new double[MaxBarCount];

        private DateTime _prevDate;
        private readonly DateTime?[] _dtm = new DateTime?[MaxBarCount + 256], _tma = new DateTime?[MaxBarCount + 256];  /* 256=arbitrary max value for lookahead */        
#else
        #region Declarations
        private static string _previousSymbol = "none";
        private static int _dllCallCount;
        private static string _memo = string.Empty;
        private static bool _gotParams, _diagTablesReady, _skipBoundaries, _belowMax = true;

        private static DataRow _tableIterRow, _barCaptureRow;
        private static DataTable _barCaptureTable, _iterTable, _tradeMgmtTable = new DataTable();

        private static double _stdDev, _basis = 0, _gainOrLoss = 0, _deltaDeviations, _deltaThreshold = 0, _bailFactor = 0, _exitFactor = 0;
        private static long _positionQuant = 0, _lookBack = 0, _sliceSize = 0, _lookAhead = 0, _percentile = 0, _buyEvents = 0, _selEvents = 0,
            _lossPause = 0, _blockConsecutive = 0, _afterLossPause = 0, _suspension = 0, _ratioBuySel = 0, _maxPositions = 0, _tradeQty = 1, _ix = 0, _dataSetIndex = 0;

        private static long[] _tSix = new long[MaxBarCount], _arTSix_i = new long[MaxBarCount], _arInner = new long[MaxBarCount], _schedTrades = new long[MaxBarCount + 256]; /* 256=arbitrary max value for lookahead */
        private static double[,] _base2DArray = new double[64, 4], _roam2DArray = new double[64, 4]; /* arbitrary upper limit that has to be >= slice size */
        private static double[] _ope = new double[MaxBarCount], _hi = new double[MaxBarCount], _lo = new double[MaxBarCount], _clos = new double[MaxBarCount],
            _baseArray = new double[1], _roamArray = new double[1], _arEucDist = new double[MaxBarCount], _arRoamDelta = new double[MaxBarCount];

        private static DateTime _prevDate;
        private readonly static DateTime?[] _dtm = new DateTime?[MaxBarCount + 256], _tma = new DateTime?[MaxBarCount + 256];  /* 256=arbitrary max value for lookahead */
        #endregion Declarations
#endif

        private readonly static object _syncLock = new object();

        public DLLops(string localConnectionString, string azureConnectionString)
        {
            if (string.IsNullOrEmpty(DataHelpers.LocalConnectionString))
            {
                DataHelpers.LocalConnectionString = localConnectionString;
            }
            if (string.IsNullOrEmpty(DataHelpers.AzureConnectionString))
            {
                DataHelpers.AzureConnectionString = azureConnectionString;
            }
        }

        public string GetBSH(string symbol, double[,] OpHiLoClos, long DayCount, long sliceSize)  
        {
            string tradeCommand;
            string barInterval = "01 day";
            _sliceSize = sliceSize;
            _skipBoundaries = false;
            DateTime now = DateTime.Now;
            _ix = DayCount -1;

            DataHelpers.SettingsFromSQL(symbol, barInterval,
                ref _lookBack, ref _sliceSize, ref _lookAhead,
                ref _percentile, ref _deltaThreshold, ref _bailFactor, ref _exitFactor,
                ref _lossPause, ref _blockConsecutive, ref _afterLossPause, ref _ratioBuySel,
                ref _maxPositions);

            for (int n = 1; n <= DayCount; n++) 
            {
                _ope[n] = OpHiLoClos[n, 0];
                _hi[n] = OpHiLoClos[n, 1];
                _lo[n] = OpHiLoClos[n, 2];
                _clos[n] = OpHiLoClos[n, 3];
                _dtm[n] = now;
                _tma[n] = now;

                if (_clos[n] < _lo[n]) { _lo[n] = _clos[n]; }
                if (_clos[n] > _hi[n]) { _hi[n] = _clos[n]; }
            }

            tradeCommand = Strategy(now, now, _ope[DayCount], _hi[DayCount], _lo[DayCount], _clos[DayCount]);
            return tradeCommand;
        }
        
        public string GetBSH(string symbol, string barInterval,
            double ope, double hi, double lo, double clos, double vol,
            string strDate, string strTime, double positionQty, int lastBar,
            string paramSet = "", bool barCapSave = false)
        {            
            var dat = Convert.ToDateTime(strDate);
            var tim = Convert.ToDateTime(strTime);

            var tradeCommand = ChartBarCycle(symbol, barInterval, dat, tim, DateTime.Now,
                ope, hi, lo, clos, (long)vol, Convert.ToInt64(positionQty), lastBar, paramSet, barCapSave);

            if (lastBar == 2)
            {
                _gotParams = false;
            }

            return tradeCommand;
        }
        
        private string ChartBarCycle(string sym, string barInterval,
            DateTime dat, DateTime tim, DateTime datim,
            double ope, double hi, double lo, double clos, long vol, long tsPosnQty,
            long lastBar, string paramSet = "", bool barCapSave = false)
        {
            string tradeCommand;
            double gainOrLoss;

            _dllCallCount += 1;
            _memo = "> ";

            /* set _dataSetIndex = zero if symbol changes  */
            if (sym.Trim() == _previousSymbol.Trim())
            { /* do nothing */ }
            else 
            { _dataSetIndex = 0; }
            _previousSymbol = sym;


            /* last bar from TradeStation call */
            if (lastBar == 1)
            {
                _dataSetIndex += 1;
            }
            else if (lastBar == 2) /* last bar from DLLmanager */
            {
                _dllCallCount = 0;
                _dataSetIndex += 1;
                _ix = 0;

                Array.Clear(_ope, 0, _ope.Length);
                Array.Clear(_hi, 0, _hi.Length);
                Array.Clear(_lo, 0, _lo.Length);
                Array.Clear(_clos, 0, _clos.Length);
                Array.Clear(_dtm, 0, _dtm.Length);
                Array.Clear(_arEucDist, 0, _arEucDist.Length);
                Array.Clear(_arRoamDelta, 0, _arRoamDelta.Length);
                Array.Clear(_schedTrades, 0, _schedTrades.Length);
                Array.Clear(_tSix, 0, _tSix.Length);
                Array.Clear(_arTSix_i, 0, _arTSix_i.Length);
                Array.Clear(_arInner, 0, _arInner.Length);

                /* re-initialize management variables */
                gainOrLoss = _basis = 0;
                _positionQuant = 0;
            }

            /* modify date variables into required types  */
            var sToday = DateTime.Today.ToString("MM/dd/yyyy");
            var tixToday = Convert.ToDateTime(sToday).Ticks;
            var tsTim = TimeSpan.FromTicks(tim.Ticks - tixToday);

            /* make diagnostic tables on first pass */
            if (!_diagTablesReady && Settings.Default.DiagMode)
            {
                lock (_syncLock)
                {
                    DataHelpers.CreateBarCaptureTable(ref _barCaptureTable);
                    DataHelpers.CreateIterTable(ref _iterTable);
                    _diagTablesReady = true;
                }
            }

            /* read params from SQL on first pass  */
            if (_gotParams == false)
            {
                if (paramSet.Length == 0)
                {
                    DataHelpers.SettingsFromSQL(
                        sym, barInterval,
                        ref _lookBack, ref _sliceSize, ref _lookAhead,
                        ref _percentile, ref _deltaThreshold, ref _bailFactor, ref _exitFactor,
                        ref _lossPause, ref _blockConsecutive, ref _afterLossPause, ref _ratioBuySel,
                        ref _maxPositions);

                    _skipBoundaries = DataHelpers.SkipBoundariesFromSQL(barInterval);
                }
                else
                {
                    var @params = paramSet.Split(',');
                    sym = @params[0];
                    barInterval = @params[1];
                    _sliceSize = Convert.ToInt64(@params[2]);
                    _lookBack = Convert.ToInt64(@params[3]);
                    _lookAhead = Convert.ToInt64(@params[4]);
                    _percentile = Convert.ToInt64(@params[5]);
                    _bailFactor = Convert.ToDouble(@params[6]);
                    _exitFactor = Convert.ToDouble(@params[7]);
                    _maxPositions = Convert.ToInt64(@params[8]);
                    _deltaThreshold = Convert.ToDouble(@params[9]);
                    _lossPause = _blockConsecutive = _afterLossPause = _ratioBuySel = 0;
                    _skipBoundaries = DataHelpers.SkipBoundariesFromSQL(barInterval);
                }

                lock (_syncLock)
                { 
                    DataHelpers.PopulateTradeManagementTable(_tradeMgmtTable);
                }
                _gotParams = true;
            }

            _barCaptureRow = _barCaptureTable.NewRow();

            /* skip weekends and after-hours  */
            if (IsWithinTradingHours(dat, tsTim))
            {
                tradeCommand = Strategy(dat, tim, ope, hi, lo, clos);
            }
            else
            {
                tradeCommand = "D/T ex";
            }

            tradeCommand = _tradeQty.ToString("00") + tradeCommand;
            tradeCommand = TradeManagement(tradeCommand, dat, tsTim);
            tradeCommand += "   [" + _dllCallCount.ToString("00") + "]  v40";

            lock (_syncLock)
            {
                /* log activities if required per settings */
                if (Settings.Default.DiagMode == true)
                {
                    if (Double.IsNaN(_deltaDeviations)) 
                    { 
                        _deltaDeviations = 0; 
                    }

                    _barCaptureRow["DataSetIndex"] = _dataSetIndex;
                    _barCaptureRow["Machine"] = Environment.MachineName.Substring(0, Math.Min(10, Environment.MachineName.Length));
                    _barCaptureRow["DllCallCount"] = _dllCallCount;
                    _barCaptureRow["Sym"] = sym;
                    _barCaptureRow["BarInterval"] = barInterval;
                    _barCaptureRow["Dat"] = dat;
                    _barCaptureRow["tsTim"] = tsTim;
                    _barCaptureRow["Datim"] = datim;
                    _barCaptureRow["Clos"] = clos;
                    _barCaptureRow["positionQty"] = tsPosnQty;
                    _barCaptureRow["lastBar"] = lastBar;
                    _barCaptureRow["TradeCommand"] = tradeCommand;
                    _barCaptureRow["DeltaThreshold"] = _deltaThreshold;
                    _barCaptureRow["BuyEvents"] = _buyEvents;
                    _barCaptureRow["SellEvents"] = _selEvents;
                    _barCaptureRow["deltaDeviations"] = _deltaDeviations;
                    _barCaptureRow["MyMemo"] = _memo.Substring(0, Math.Min(256, _memo.Length));

                    _barCaptureTable.Rows.Add(_barCaptureRow);
                }
            }

            /* last bar triggers addition to Summary SQL table */
            if (lastBar == 1 || lastBar == 2)
            {

                var summaryTable = MakeSummaryFromBarCapture(_barCaptureTable, "GainOrLoss");

                var purgePreviousRecords = _dataSetIndex == -1;

                /* Last bar from TradeSim */
                if (lastBar == 2 && summaryTable.Rows.Count > 0) 
                {
                    DataHelpers.Table2sql("Summary", summaryTable, purgePreviousRecords);
                }

                if (barCapSave && Settings.Default.DiagMode)
                {
                    switch (lastBar)
                    {
                        case 1:  /* from TradeStation */
                            DataHelpers.Table2sql("BarCapture1", _barCaptureTable, purgePreviousRecords);
                            break;
                        case 2:  /* from DLLmanager */
                            DataHelpers.Table2sql("BarCapture", _barCaptureTable, purgePreviousRecords);
                            break;
                    }

                    if (Settings.Default.IterMode)
                    {
                        DataHelpers.Table2sql("tblIter", _iterTable, purgePreviousRecords);
                    }
                }

                if (lastBar == 2)
                {
                    /* if Symbol is attached to Pool, call data aggregator */
                    int Pool = 0;
                    DataTable dtSymbols;
                    dtSymbols = DataHelpers.FetchTable("Symbols");
                    DataRow[] drow = dtSymbols.Select("Sym = '" + sym.Trim() + "'");
                    if (drow.Length > 0)
                    {
                        Pool = Convert.ToInt32(drow[0]["Pool"]);
                    }
                    if (Pool > 0)
                    {
                        DataHelpers.BarCapPoolpopulate(Pool, sym, _barCaptureTable);
                        DataHelpers.PoolBarCap2SQL();
                        DataHelpers.PoolBarCap.Clear();
                    }
                }


                /* delete all table rows, ready for the next cycle */
                _barCaptureTable.Clear();
                _iterTable.Clear();
            }

            return tradeCommand;
        }

        public DataTable MakeSummaryFromBarCapture(DataTable myTable, string GainLossColumn) 
        {
            double gainOrLoss, normalizedGainOrLoss, stdDev;
            double OneDayLoad = 0;
            double CapitalLoad = 0;
            double OneTradeLoad = 0;
            double Quant = 0;
            double ROIpercent = 0;
            double normalizedGainLossTotal = 0;
            double WinCount = 0;
            double LossCount = 0;
            double winLossRatio = 0;
            double sumOfCloses = 0;
            double AverageClose = 0;
            double GainLossPct = 0;
            long nCount = 0;

            /* develop the standard deviation of gain/loss */
            var gainLossList = new List<double>();

            /* iterate thru BarCapture, develop summary values */
            foreach (DataRow dr in myTable.Rows)
            {
                nCount += 1;
                sumOfCloses += Convert.ToDouble(dr["Clos"]);
                gainOrLoss = Convert.ToDouble(dr["GainOrLoss"]);
                normalizedGainOrLoss = Convert.ToDouble(dr[GainLossColumn]);
                if (gainOrLoss != 0)
                {
                    gainLossList.Add(normalizedGainOrLoss);
                    normalizedGainLossTotal += normalizedGainOrLoss;
                    if (gainOrLoss > 0) { WinCount += 1; }
                    if (gainOrLoss < 0) { LossCount += 1; }
                }

                if (Quant > 0 ) /* use Quant from previous record */
                {
                    OneDayLoad = Quant * Convert.ToDouble(dr["Clos"]) ;
                    OneTradeLoad += OneDayLoad;

                    if (normalizedGainOrLoss != 0) 
                    {
                        OneTradeLoad = OneTradeLoad * (normalizedGainOrLoss / gainOrLoss);
                        CapitalLoad += OneTradeLoad;
                        OneTradeLoad = 0;
                    }
                }
                Quant = Math.Abs(Convert.ToDouble(dr["myPositionQuant"]));  /* set Quant for next record */
            }
            stdDev = MathHelpers.StdDev(gainLossList);

            if (CapitalLoad > 0) { ROIpercent = (100.0 * 365.0 * normalizedGainLossTotal) / (CapitalLoad); }

            if (LossCount + WinCount > 0) { winLossRatio = WinCount / (LossCount + WinCount); }
            else { winLossRatio = -1.0; }

            if (nCount > 0) { AverageClose = sumOfCloses / nCount; }
            if (AverageClose > 0) { GainLossPct = 100 * normalizedGainLossTotal / AverageClose; }

            /* make summary table */
            var enumSum = from r in myTable.AsEnumerable()
                          where (r.Field<double>(GainLossColumn) != 0)
                          group r by new
                          {
                              Sym = r.Field<string>("Sym"),
                              BarInterval = r.Field<string>("BarInterval"),
                              DataSetIndex = r.Field<long>("DataSetIndex")
                          }
                          into g
                          select new
                          {
                              Pkey = 0
                              ,Machine = Environment.MachineName.Substring(0, Math.Min(10, Environment.MachineName.Length))
                              ,g.Key.Sym
                              ,g.Key.BarInterval
                              ,g.Key.DataSetIndex
                              ,RecCount = g.Count()
                              ,TotalGainLoss = Math.Round(g.Sum(x => x.Field<double>(GainLossColumn)), 6)
                              ,GainLossPct
                              ,AverageClose
                              ,StdDev = stdDev
                              ,WinLossRatio = winLossRatio
                              ,WinCount
                              ,LossCount
                              ,ROIpct = ROIpercent
                              ,LastUpated = DateTime.Now
                          };

            var summaryTable = enumSum.ToDataTable();
            return summaryTable;
        }

        private string Strategy(DateTime dat, DateTime tim, double vOpe, double vHi, double vLo, double vClos)
        {
            string rtn, memo, imemo;
            long nLastbar, nTarget, intCount, pointer, iterNum;
            bool doCalc = true, doInner;
            DateTime? dtBak, dtFut;
            double roamDelta = 0, interval, tally, deltaCume, itemCount, deltaAvg;
            double[] statGroupBoundary = new double[100], arEucDistSorted = new double[MaxBarCount];

            if (_belowMax)
            {
                _ix += 1;
                iterNum = 0;

                Array.Resize(ref _baseArray, 1 + (Int32)_sliceSize);
                Array.Clear(_baseArray, 0, _baseArray.Length);

                Array.Resize(ref _roamArray, 1 + (Int32)_sliceSize);
                Array.Clear(_roamArray, 0, _roamArray.Length);

                Array.Clear(_base2DArray, 0, _base2DArray.Length);
                Array.Clear(_roam2DArray, 0, _roam2DArray.Length);

                if (_ix >= MaxBarCount)
                {
                    _belowMax = false;
                 //   MessageBox.Show("Maximum number of records has been reached.", "ERROR IN DLL CALL", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return "error - Ix";
                }

                _ope[_ix] = vOpe;
                _hi[_ix] = vHi;
                _lo[_ix] = vLo;
                _clos[_ix] = vClos;
                _dtm[_ix] = dat;
                _tma[_ix] = tim;

                dtBak = _dtm[Math.Max(1, _ix - _sliceSize - 1)];
                if (_skipBoundaries && (dtBak == null || dtBak != dat))
                {
                    doCalc = false;
                    memo = "dtBak issue, ";

                    if (!_memo.Contains(memo)) 
                    { 
                        _memo += memo; 
                    }
                }

                /* make Base slice array */
                for (int i = 1; i <= _sliceSize; i++)
                {
                    pointer = _ix - _sliceSize + i;
                    if ((pointer >= 1) && (-1 + pointer >= 1) && _clos[pointer] > 0 && _clos[pointer - 1] > 0)
                    {
                        if (_skipBoundaries)
                        {
                            _baseArray[i] = _clos[pointer] - _clos[pointer - 1];
                        }
                        else 
                        {
                            _base2DArray[i, 0] = _ope[pointer] - _ope[pointer - 1];
                            _base2DArray[i, 1] = _hi[pointer] - _hi[pointer - 1];
                            _base2DArray[i, 2] = _lo[pointer] - _lo[pointer - 1];
                            _base2DArray[i, 3] = _clos[pointer] - _clos[pointer - 1];
                        }
                    }
                    else
                    {
                        doCalc = false;
                        memo = "base slice, ";
                        if (!_memo.Contains(memo)) { _memo += memo; }
                    }
                }

                /* inner loop - compared to Base slice */
                for (long nInner = _ix - _lookBack + 1; nInner <= _ix - _sliceSize; nInner++)
                {
                    doInner = true;
                    imemo = "";

                    dtBak = _dtm[Math.Max(1, nInner - _sliceSize - 1)];
                    dtFut = _dtm[Math.Max(1, nInner + _lookAhead + 1)];

                    if (_skipBoundaries && (dtBak == null || dtFut == null || dtBak != dtFut))
                    {
                        doInner = false;
                        imemo += "dtBak dtFut - " + dtBak?.ToString("MM/dd/yyyy") + " = " + dtFut?.ToString("MM/dd/yyyy") + ", ";
                        imemo += "nInTm " + _tma[nInner < 0 ? 0 : nInner]?.ToString("hh:mm:ss") + ", ";
                    }

                    nLastbar = nInner;
                    nTarget = nInner + _lookAhead;

                    if (nLastbar >= 1 && nTarget >= 1 && _clos[nLastbar] > 0 && _clos[nTarget] > 0)
                    {
                        if ((_dtm[nTarget] == _dtm[nLastbar]) || !_skipBoundaries )
                        {
                            roamDelta = _clos[nTarget] - _clos[nLastbar];
                            imemo += "lastbar Tm " + _tma[nLastbar]?.ToString("hh:mm:ss") + ", ";
                        }
                        else 
                        {
                            doInner = false;
                            imemo += "lastbar Tm " + _tma[nLastbar]?.ToString("hh:mm:ss") + ", ";
                        }
                    }
                    else
                    {
                        doInner = false;
                        imemo += "lastbar Target " + nLastbar.ToString() + "  " + nTarget.ToString() + ", ";
                    }

                    for (int i = 1; i <= _sliceSize; i++)
                    {
                        pointer = nInner - _sliceSize + i;
                        if ((pointer >= 1) && (-1 + pointer >= 1) && _clos[pointer] > 0 && _clos[pointer - 1] > 0)
                        {
                            if ((_dtm[pointer] == _dtm[pointer - 1]) || !_skipBoundaries)
                            {
                                if (_skipBoundaries)
                                {
                                    _roamArray[i] = _clos[pointer] - _clos[pointer - 1];
                                }
                                else
                                {
                                    _roam2DArray[i, 0] = _ope[pointer] - _ope[pointer - 1];
                                    _roam2DArray[i, 1] = _hi[pointer] - _hi[pointer - 1];
                                    _roam2DArray[i, 2] = _lo[pointer] - _lo[pointer - 1];
                                    _roam2DArray[i, 3] = _clos[pointer] - _clos[pointer - 1];
                                }
                            }
                        }
                        else
                        {
                            doInner = false;
                            imemo += "inner pointer " + pointer.ToString() + ", ";
                            imemo += "tm " + _tma[pointer < 0 ? 0 : pointer]?.ToString("hh:mm:ss") + ", ";
                        }
                    }

                    if (doInner)
                    {
                        /* accumulate analysis data */
                        iterNum += 1;

                        _arInner[iterNum] = nInner;
                        _arRoamDelta[iterNum] = roamDelta;
                        if (_skipBoundaries)
                        {
                            _arEucDist[iterNum] = MathHelpers.EucDist(_baseArray, _roamArray);
                        }
                        else 
                        {
                            _arEucDist[iterNum] = MathHelpers.EucDist2(_base2DArray, _roam2DArray, _sliceSize);
                        }                        

                        if (Settings.Default.DiagMode && Settings.Default.IterMode &&
                            _dllCallCount > 30000 && _dllCallCount < 35000)    /* specific range for debugging; max rows seems to be about 2 million  */
                        {
                            _tableIterRow = _iterTable.NewRow();
                            _tableIterRow["Idx"] = _dataSetIndex;
                            _tableIterRow["Machine"] = Environment.MachineName.Substring(0, Math.Min(10, Environment.MachineName.Length));
                            _tableIterRow["DllCallCount"] = _dllCallCount;
                            _tableIterRow["iterNum"] = iterNum;
                            _tableIterRow["arInner"] = _arInner[iterNum];
                            _tableIterRow["RoamDelta"] = _arRoamDelta[iterNum];
                            _tableIterRow["arEucDist"] = _arEucDist[iterNum];
                            _tableIterRow["MyMemo"] = "> " + imemo;
                            _iterTable.Rows.Add(_tableIterRow);
                        }
                    }
                    else
                    {
                        if (Settings.Default.DiagMode && Settings.Default.IterMode &&
                            _dllCallCount > 30000 && _dllCallCount < 35000)
                        {
                            _tableIterRow = _iterTable.NewRow();
                            _tableIterRow["Idx"] = _dataSetIndex;
                            _tableIterRow["Machine"] = Environment.MachineName.Substring(0, Math.Min(10, Environment.MachineName.Length));
                            _tableIterRow["DllCallCount"] = _dllCallCount;
                            _tableIterRow["iterNum"] = iterNum;
                            _tableIterRow["arInner"] = 0;
                            _tableIterRow["RoamDelta"] = 0.0;
                            _tableIterRow["arEucDist"] = 0.0;
                            _tableIterRow["MyMemo"] = "> NO iteration, Ix " + _ix.ToString() + ",  " + imemo;
                            _iterTable.Rows.Add(_tableIterRow);
                        }
                    }
                } /* inner loop end */

                if (doCalc)
                {
                    tally = 0;
                    intCount = 0;
                    interval = iterNum * _percentile / 100.0;                    

                    Array.Resize(ref arEucDistSorted, 1 + (int)iterNum);
                    Array.Copy(_arEucDist, arEucDistSorted, 1 + (int)iterNum);
                    Array.Sort(arEucDistSorted);                    

                    for (int i = 0; i <= iterNum; i++)
                    {
                        tally += 1;
                        if (tally >= interval)
                        {
                            tally = 0;
                            statGroupBoundary[intCount] = arEucDistSorted[i];
                            intCount = Math.Min(intCount + 1, -1 + _percentile);
                        }
                    }

                    /* accumulate results */
                    _deltaDeviations = _deltaThreshold;
                    ConvertDeltaThreshold(ref _deltaDeviations);

                    deltaCume = itemCount = 0;
                    for (int i = 1; i <= iterNum; i++)
                    {
                        if (_arEucDist[i] < statGroupBoundary[0])
                        {
                            deltaCume += _arRoamDelta[i];
                            itemCount += 1.0;
                        }
                    }

                    if (itemCount == 0) 
                    { 
                        itemCount = 1.0; 
                    }

                    if (iterNum >= 0.5 * _lookBack)
                    {
                        deltaAvg = deltaCume / itemCount;
                    }
                    else
                    {
                        _memo += "iter min fail, ";
                        deltaAvg = 0;
                    }

                    rtn = "hold";
                    if (deltaAvg >= +1 * _deltaDeviations)
                    {
                        rtn = "buyT";
                    }
                    if (deltaAvg <= -1 * _deltaDeviations)
                    {
                        rtn = "selT";
                    }

                    _memo += "Ix " + _ix.ToString("N0").PadLeft(6, ' ') + ", ";
                    _memo += "iters " + iterNum.ToString("N0").PadLeft(6, ' ') + ", ";
                    _memo += "boundary0 " + statGroupBoundary[0].ToString("N8").PadLeft(8, ' ') + ", ";
                    _memo += "deltaCume " + deltaCume.ToString("N3").PadLeft(8, ' ') + ", ";
                    _memo += "itemCount " + itemCount.ToString("N0").PadLeft(6, ' ') + ", ";
                    _memo += "deltaAvg " + deltaAvg.ToString("N3").PadLeft(8, ' ') + ", ";
                    _memo += "deltaDev " + _deltaDeviations.ToString("N3").PadLeft(8, ' ') + ", ";
                    _memo += rtn + ", ";
                }
                else
                {
                    rtn = @"noCalc";
                }
            }
            else
            {
                rtn = "maxFail";
            }

            Array.Clear(arEucDistSorted, 0, arEucDistSorted.Length);
            return rtn;
        }  /* end Strategy */

        private string TradeManagement(string tradeCommand, DateTime dat, TimeSpan tsTim)
        {
            long tradeQty, denom, tvalSchedTrades = 0, tvalPositionQuant = 0;
            string rtn, oldCmd, newCmd, quantChange, schedTradesZero = "", tvalOldCmd = "";
            bool matched = false;
            double potential;

            _gainOrLoss = 0;

            /* break concatenated command into numeric and text parts */
            oldCmd = tradeCommand.Substring(2, Math.Min(3, tradeCommand.Length - 2));
            tradeQty = Convert.ToInt32(tradeCommand.Substring(0, 2));
            newCmd = oldCmd;
            rtn = tradeCommand;

            if (_dllCallCount + _lookAhead > MaxBarCount) 
            { 
                return "maxFail2"; 
            }

            /* exit trades when market becomes closed (D/T) or no calc (noC) */
            if (oldCmd == "D/T" || oldCmd == "noC")
            {
                if (_basis != 0)
                {
                    oldCmd = OutNow(ref schedTradesZero, tradeQty, out rtn, oldCmd, out newCmd);
                }
            }

            /* Exit open trades if date changes  */
            var day1 = new DateTime(1, 1, 1);
            if (dat != day1 && dat > _prevDate && _basis != 0 && _skipBoundaries)
            {
                oldCmd = OutNow(ref schedTradesZero, tradeQty, out rtn, oldCmd, out newCmd);
            }
            _prevDate = dat;

            /* see if trade winning or losing */
            potential = 0;
            if (_basis != 0.0)
            {
                potential = ((double)_positionQuant * _clos[_ix]) - _basis;
            }

            /* exit losing trade if past boundary */
            if (potential < 0
                && potential < _stdDev * (double)_positionQuant * _bailFactor
                && _bailFactor > 0)
            {
                oldCmd = OutNow(ref schedTradesZero, tradeQty, out rtn, oldCmd, out newCmd);
            }

            /* exit winning trade if past boundary */
            if (potential > 0
                && potential > _stdDev * (double)_positionQuant * _exitFactor
                && _exitFactor > 0)
            {
                oldCmd = OutNow(ref schedTradesZero, tradeQty, out rtn, oldCmd, out newCmd);
            }

            /* Hold everything if positions are at max  */
            if (Math.Abs(_positionQuant) >= Math.Abs(_maxPositions))
            {
                if (oldCmd == "buy" || oldCmd == "sel")
                {
                    oldCmd = newCmd = "hol_";
                }
            }

            /* manage only buy, sell, and hold;  everything else falls through */
            if (oldCmd == "buy" || oldCmd == "sel" || oldCmd == "hol")
            {
                denom = Math.Max(1, Math.Abs(_positionQuant));

                foreach (DataRow tradeMgmtRow in _tradeMgmtTable.Rows)
                {
                    /* convert parameters in table to local variables */
                    tvalOldCmd = tradeMgmtRow["oldCmd"].ToString().Trim();
                    tvalSchedTrades = Convert.ToInt32(tradeMgmtRow["schedTrades"].ToString().Trim());
                    tvalPositionQuant = Convert.ToInt32(tradeMgmtRow["positionFlag"].ToString().Trim());

                    if (tvalOldCmd == oldCmd && tvalSchedTrades == _schedTrades[_dllCallCount] && tvalPositionQuant == (_positionQuant / denom))
                    {
                        /* get revised command */
                        matched = true;
                        newCmd = tradeMgmtRow["command"].ToString();

                        /* calculate gain, loss, basis */
                        switch (newCmd)
                        {
                            case "D/T":
                                if (_basis < 0)
                                {
                                    _gainOrLoss = -(((double)Math.Abs(_positionQuant) * _clos[_ix]) + _basis);
                                }
                                else if (_basis > 0)
                                {
                                    _gainOrLoss = (((double)Math.Abs(_positionQuant) * _clos[_ix]) - _basis);
                                }
                                else
                                {
                                    _gainOrLoss = 0;
                                }

                                _basis = 0;
                                _positionQuant = 0;
                                break;

                            case "hol_":
                            case "hol#":
                            case "hold":
                            case "holx":
                                _gainOrLoss = 0;
                                break;

                            case "buy":
                            case "buyx":
                            case "buyz":
                                if (_basis >= 0)
                                {
                                    _gainOrLoss = 0;
                                    _basis += _clos[_ix];
                                }
                                else
                                {
                                    _gainOrLoss = -(((double)Math.Abs(_positionQuant) * _clos[_ix]) + _basis);
                                    _basis = 0;
                                    _positionQuant = 0;
                                }
                                break;

                            case "sel":
                            case "sell":
                            case "selx":
                            case "selz":
                                if (_basis <= 0)
                                {
                                    _gainOrLoss = 0;
                                    _basis -= _clos[_ix];
                                }
                                else
                                {
                                    _gainOrLoss = (((double)Math.Abs(_positionQuant) * _clos[_ix]) - _basis);
                                    _basis = 0;
                                    _positionQuant = 0;
                                }
                                break;

                            default:
                                _gainOrLoss = 0;
                                break;
                        }

                        /* update position amount */
                        quantChange = tradeMgmtRow["quantChange"].ToString();
                        switch (quantChange)
                        {
                            case "X":
                                /* nothing */
                                break;

                            case "Z":
                                _positionQuant = 0;
                                break;

                            case "I":
                                _positionQuant += 1;
                                break;

                            case "J":
                                _positionQuant += -1;
                                break;
                        }

                        /* zero out future trades */
                        if (tradeMgmtRow["schedTradesChange"].ToString().Trim() == "all 0")
                        {
                            for (int i = 1; i <= _lookAhead; i++)
                            {
                                _schedTrades[_dllCallCount + i] = 0;
                                schedTradesZero += (_dllCallCount + i).ToString() + " ";
                            }
                        }

                        /* plan reversing trade at lookahead */
                        if (quantChange != "Z")
                        {
                            _schedTrades[_dllCallCount + _lookAhead] =
                               Convert.ToInt32(tradeMgmtRow["At_lookahead"].ToString());
                        }

                        /* combination of parameters is error condition */
                        if (tradeMgmtRow["other"].ToString().Trim() == "call error")
                        {
                            newCmd = "callErr";
                        }
                    }

                    if (matched)
                    {
                        break;
                    }
                }

                /* got expected result, or not */
                rtn = matched ? tradeQty.ToString("00") + newCmd : "00mgmtErr";
            }

            /* revoke suspension if it reaching value per settings */
            if (_suspension >= _afterLossPause)
            {
                _suspension = 0;
            }

            /* implement suspension */
            if (_suspension > 0 && (newCmd == "buy" || newCmd == "sel"))
            {
                newCmd = "hol#";
                _positionQuant = 0;
                _schedTrades[_dllCallCount + _lookAhead] = 0;   /* cancel reversing trade */
            }

            /* increment suspension, if already started */
            if (_suspension > 0 && newCmd == "hol.")
            {
                _suspension += 1;
            }

            /* start suspension after loss */
            if (_gainOrLoss < 0 && _suspension == 0)
            {
                _suspension = 1;
            }

            lock (_syncLock)
            {
                /* save variables in log file, per settings */
                if (Settings.Default.DiagMode)
                {
                    _barCaptureRow["DataSetIndex"] = _dataSetIndex;
                    _barCaptureRow["Machine"] = Environment.MachineName.Substring(0, Math.Min(10, Environment.MachineName.Length));
                    _barCaptureRow["dllCallCount"] = _dllCallCount;
                    _barCaptureRow["Dat"] = dat;
                    _barCaptureRow["tsTim"] = tsTim;
                    _barCaptureRow["tradeCommand"] = tradeCommand;
                    _barCaptureRow["Matched3"] = matched;
                    _barCaptureRow["oldCmd"] = oldCmd;
                    _barCaptureRow["tradeQty"] = tradeQty;
                    _barCaptureRow["varOldCmd"] = tvalOldCmd;
                    _barCaptureRow["varSchedTrades"] = tvalSchedTrades;
                    _barCaptureRow["varPositionQuant"] = tvalPositionQuant;
                    _barCaptureRow["myPositionQuant"] = _positionQuant;
                    _barCaptureRow["myPositionRev"] = 0;
                    _barCaptureRow["schedTradesZero"] = schedTradesZero;
                    _barCaptureRow["countPlusLookahead"] = _dllCallCount + _lookAhead;
                    _barCaptureRow["schedTradesNewValue"] = _schedTrades[_dllCallCount + _lookAhead];
                    _barCaptureRow["newCmd"] = newCmd;
                    _barCaptureRow["GainOrLoss"] = _gainOrLoss;
                    _barCaptureRow["Suspension"] = _suspension;
                }
            }

            /* re-initialize variables */
            if (_suspension > 0)
            {
                _gainOrLoss = _basis = 0;
                _positionQuant = 0;
            }

            return rtn;
        }  /* end TradeManagement */

        private string OutNow(ref string schedTradesZero, long tradeQty, out string rtn, string oldCmd, out string newCmd)
        {
            if (_basis > 0) 
            { 
                oldCmd = "selz"; 
            }
            else if (_basis < 0) 
            { 
                oldCmd = "buyz";
            }

            newCmd = oldCmd;
            rtn = tradeQty.ToString("00") + newCmd;

            _gainOrLoss = ((double)_positionQuant * _clos[_ix]) - _basis;
            _positionQuant = 0;
            _basis = 0;            

            for (int i = 1; i <= _lookAhead; i++)
            {
                _schedTrades[_dllCallCount + i] = 0;
                schedTradesZero += (_dllCallCount + i).ToString() + " ";
            }

            return oldCmd;
        }

        private bool IsWithinTradingHours(DateTime dat, TimeSpan tsTim)
        {
            if (dat.DayOfWeek == DayOfWeek.Saturday || dat.DayOfWeek == DayOfWeek.Sunday)
            {
                return false;
            }
           
            TimeSpan shutdownTime = new TimeSpan(22, 0, 0), startupTime = new TimeSpan(6, 30, 0); // TODO: make this based on current timezone at runtime
            if (TimeSpan.Compare(tsTim, shutdownTime) == 1 || TimeSpan.Compare(startupTime, tsTim) == 1)
            {
                return false;
            }
            return true;
        }

        private void ConvertDeltaThreshold(ref double deltaThreshold)
        {
            double newThreshold;
            var priceList = new List<double>();

            for (long i = Math.Max(2, _ix - _sliceSize - _lookAhead); i <= _ix; i++)  /* revised 05/15/20 */
            {
                if ((_dtm[i] == _dtm[i - 1]) || !_skipBoundaries)
                {
                    priceList.Add(_clos[i] - _clos[i - 1]);
                }
            }

            _stdDev = MathHelpers.StdDev(priceList);
            newThreshold = deltaThreshold * _stdDev;
            deltaThreshold = newThreshold;
        }        
    }
}