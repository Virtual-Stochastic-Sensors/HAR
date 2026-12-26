# Data/Model
- ___data.gz___ - Casas Aruba dataset (https://doi.org/10.5281/zenodo.15708568)

- ___aruba.jpg___ - Picture of the system showing the sensor setup

- ___.csv___ seperated by `;` in english number format

- __immidiate.csv__
	
	csv-Table containing the probabilities

	|Activity|Next Activity|Probability / relative Frequency|Count / absolute Frequency|
	|________|_____________|________________________________|__________________________|
	| Activity 1| Activity 2|   0.3      |  30 |
	| Activity 1| Activity 2|0.7|70|
	|...|...|...|...|

- __output_place_60s.csv__

	csv-Table containing the probability of emmitting a symbol within 60s time frame while in state `Activity`

	|Activity|M001|M002|...|M031|
	|---|---|---|---|
	|Bed_to_Toilet|0.00...|0.00...|...|0.08...|
	|...|...|...|...|...|

- timed_\<n>.csv

	Contians every n-th sample for timed transition from current activity to next
	For the experiments `1` was used.

	|Current Activity|Next Activity|Time in s|
	|---|---|---|
	|Sleeping|van_Sleeping|20272.4...|
    |Sleeping|van_Sleeping|15569.9...|
    |...| ...|...|
	|\<Activity>|van_\<Activity>| XXXX.XXXX|


# Data/Experiments

## ./Real/set_\<n> {real}

- ___.csv___ seperated by `,` in english number format

- trace_\<n>.csv
	containing the timestamp, the symbol that was submitted and the activity that was performed if known

	bases on the CasasAruba Dataset

	|timestamp|sensor|current_activity|
	|---|---|---|
	|2010-11-04 00:03:50.2...|M003|sleeping|
	|2010-...|M003|sleeping|
	|2010-...|M003||
	|...|...|...|

## ./Simulated

- ___.csv.gz\:___ gz-compressed csv-file, same format as the real traces 

	see [./Real/set_\d+](#real)


## ./Decoded/{Real,Simulated}

The decoded paths, saved so that another distance measure can be calculated without decoding the traces again.

- ___\<sensor setup>.csv.gz___ - gz-compressed csv-file, seperated by `;`. One file contains the paths of all traces for this sensor setup (format of the sensor setup: see [./Results](#results)).

	|trace|trace_sha256|model_sha256|trace_length|time_slices|path|
	|---|---|---|---|---|---|
	|set_01/trace_01.csv|9f2c...|51ab...||5749|0=Sleeping\|112=Sleeping -> Bed_to_Toilet\|115=Bed_to_Toilet\|...|
	|trace_0001.csv.gz|...|...|1000|1001|...|

	- _trace_ - name of the trace in ./Real or ./Simulated
	- _trace_sha256_ - SHA256 of the uncompressed trace without carriage returns, so it is the same for Windows and Linux line endings
	- _model_sha256_ - SHA256 of the model files and the decoder settings
	- _trace_length_ - number of decoded steps, empty if the whole trace was decoded
	- _time_slices_ - number of 60s time slices in the path (the initial state is the first one)
	- _path_ - `time slice=place` for every time slice in which the place changes

	If a trace or a model file changes, the hash does not match anymore and the trace is decoded again. If the decoder itself is changed, increase `DECODER_VERSION` in Experiments.cs.

## ./Results

- ___{Real,Simulated}___ - confusion matrices, precision, recall and F1-Score for every sensor setup and trace

- ___analysis(\_wo\...).csv___ - csv File `;` serperated in german number format containing the average results (F1-Score, Macro Avg) including the 99% confidence interval for  different sensor setups and different simulated trace length

	analysis\_wo\_... contain the results without the specified activities (`none`,`enter`,`leave`)

	Sensor setup format:

	- \+/\- indicates whether the following list of sensors are included or excluded.
	- A `,` seperated list of Sensor (M001-M031)
	- or `all` for all sensor

	|Experiment|"-all"|"+M007,...,M027"|"-M003,...,M031"|...|
	|---|---|---|---|---|
    |Real|0,0815...|0,3834...|... |...|
	|Trace01000|0,1837...|0,6539...|...|...|
	|Trace02500|...|...|...|...|
	|...|...|...|...|...|
	
	analysis...\_final.csv - contains the sensor results for the best/worst sensor setups: based on the combined ranking of F1-Score, precision and recall (see results.xlsx), and on `quality_wo_none_enter_leave` of each distance measure

- ___heatMap(\_\*).csv___ - They contain all the average scores `with sensor - without sensor`

	
	-> A value >0 indicates that the experiments with this sensor performed better than without the sensor.
	
	The suffix of the file indicates whether it only includes the simulated values, the real values or `real - simulated`

	||M001|M002|...|M031|
	|---|---|
	|F1-Score|0,012...|0,0105...|...|-0,0117...|
	|...|...|...|...|...|
	|Recall-Macro|0,027...|...|...|...|

- ___results.xlsx___ - Contains a summery of the results, as well as diagrams and such, for F1-Score, precision and recall as well as for both distance measures

- ___aruba TopFlop\_{real,sim}.jpg___ - 10 best (green) and 10 worst (red) sensors

- ___aruba TopFlop\_combined.jpg___ - both in one picture, left half of a sensor: real, right half: simulated

### ./Results/\<distance measure>

The type-3 reconstruction quality `1 - distance / normalization factor` for the distance measure:

|Name|Distance|Normalization factor|Quality is equal to|
|---|---|---|---|
|Hamming|number of wrong time slices|number of time slices|accuracy|
|EqualWeights|every wrong time slice counts 1 / (time slices of its real activity), divided by the number of real activities|1|macro-average recall|

- ___Real/\<sensor setup>.csv___, ___Simulated/\<trace length>/\<sensor setup>.csv___ - number of time slices, distance, normalization factor and quality for every trace. The columns with `_wo_...` do not contain the time slices of the specified activities.

- ___analysis(\_wo\_...)(\_final).csv___ - average quality including the 99% confidence interval, same format as above

- ___heatMap(\_real|\_sim).csv___ - average quality `with sensor - without sensor`, same format as above

- ___aruba TopFlop\_{real,sim,combined}.jpg___ - 10 best and 10 worst sensors according to `quality_wo_none_enter_leave` in the heatMap files

- ___aruba results marked sensors.jpg___ - sensors above (green) and below (red) the average of `real - simulated`, `quality_wo_none_enter_leave` in heatMap.csv

# Run

`HumanActivityRecognition.Net <path to Data directory> [distance measure...]`

Without a distance measure, all of them are calculated, e.g. `HumanActivityRecognition.Net Data EqualWeights` only calculates this one. Traces that are already in ./Decoded are not decoded again.

To add a distance measure, derive a class from `Distance` (folder Distances) and add it to `Distance.All`.
