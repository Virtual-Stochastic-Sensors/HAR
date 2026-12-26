# Human Activity Recognition with Virtual Stochastic Sensors

Virtual Stochastic Sensors (VSS) reconstruct the hidden behavior of a system from its observable output. This repository uses them to recognize the activities of a resident from the motion sensors of a smart home, and to answer the question:

> Can a simulation predict how well a sensor setup will work in reality, before the sensors are installed?

The apartment from the CASAS Aruba dataset is modeled as one Augmented Stochastic Petri Net (ASPN). The model is used to simulate traces and to reconstruct the activities, with the Proxel method, from both the simulated and the recorded traces. The reconstruction quality of different sensor setups is then compared between simulation and reality.

The repository contains the source code, the model, the traces, the decoded paths and all results. It belongs to the paper *Validating the Simulation-Based Reconstruction Quality of Virtual Stochastic Sensors for Human Activity Recognition* by Pascal Krenckel and Claudia Krull (in preparation).

![Apartment with the motion sensors M001 to M031](HumanActivityRecognition.Net/Data/Model/aruba.jpg)

## Results

The measure is the type-3 reconstruction quality, `1 - E[distance] / normalization factor`, with two distances:

- **Hamming:** every wrong time slice counts the same. The quality is equal to the accuracy.
- **EqualWeights:** every activity has the same influence, no matter how long it lasts. The quality is equal to the macro-average recall.

The macro-average F1-score is calculated for comparison.

| Measure | Rank correlation of simulation and reality | All 31 sensors | 10 best sensors according to the simulation |
|---|---|---|---|
| Hamming | 0.49 | 0.877 | 0.844 |
| EqualWeights | 0.80 | 0.784 | 0.757 |
| Macro-average F1-score | 0.80 | 0.759 | 0.778 |

- The rank correlation is Spearman's ρ over 56 sensor setups, using simulated traces with 20,000 time steps.
- The last two columns are the mean values on the recorded data. For each measure, the 10 best sensors were selected with that measure. For the F1-score, a combined ranking of F1-score, precision and recall was used.
- Time slices without an activity and the activities `Enter_Home` and `Leave_Home` are not included.

The simulation ranks the sensor setups well if all activities have the same weight. With the Hamming distance, the long activities `Sleeping` and `Relax` dominate the result.

![10 best (green) and 10 worst (red) sensors with equal weights](HumanActivityRecognition.Net/Data/Experiments/Results/EqualWeights/aruba%20TopFlop_combined.jpg)

*The 10 best (green) and 10 worst (red) sensors with EqualWeights. Left half: recorded data, right half: simulation.*

All tables and charts are in [results.xlsx](HumanActivityRecognition.Net/Data/Experiments/Results/results.xlsx).

## Projects

| Folder | Content |
|---|---|
| `ASPN.Net` | Library for ASPNs with a single token: model, simulation and Proxel method |
| `HumanActivityRecognition.Net` | Main program: simulates and decodes the traces and evaluates all sensor setups |
| `HumanActivityRecognition.Net/Data` | Model, traces, decoded paths and results |
| `CasasArubaParser` | Creates the model files from the CASAS Aruba dataset |
| `TraceConverter` | Converts tab-separated traces (`time step`, `sensors`, `activity`) to the csv format used here |
| `ASPN.Net.Test` | Unit tests |

## Data

**All files in the `Data` folder and their formats are explained in the [ReadMe of the Data folder](HumanActivityRecognition.Net/Data/ReadMe.md).** In short:

| Folder | Content |
|---|---|
| [`Model`](HumanActivityRecognition.Net/Data/Model) | Dataset, picture of the apartment and the model files |
| [`Experiments/Real`](HumanActivityRecognition.Net/Data/Experiments/Real) | 39 recorded traces |
| [`Experiments/Simulated`](HumanActivityRecognition.Net/Data/Experiments/Simulated) | 100 simulated traces |
| [`Experiments/Decoded`](HumanActivityRecognition.Net/Data/Experiments/Decoded) | Decoded paths of all sensor setups |
| [`Experiments/Results`](HumanActivityRecognition.Net/Data/Experiments/Results) | Results of all sensor setups, summary tables, charts and sensor images |

## Getting started

### Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download) to build and run the projects from the command line
- To open `HumanActivityRecognition.slnx`: Visual Studio 2022 version 17.14 or newer, or .NET SDK 9.0.200 or newer

The repository contains about 225,000 mostly small files, so cloning can take a while. Some paths are long. On Windows, allow long paths when cloning:

```
git clone -c core.longpaths=true https://github.com/Virtual-Stochastic-Sensors/HAR.git
cd HAR
```

### Run the experiments

> **Number format:** the saved result files use the German number format, and the program reads them with the format of your system. With another format, e.g. English, it stops with an exception. On Linux, start it with `LC_ALL=de_DE.UTF-8` as shown below. On Windows, set the regional format to German.

```
LC_ALL=de_DE.UTF-8 dotnet run -c Release --project HumanActivityRecognition.Net -- HumanActivityRecognition.Net/Data
```

The first argument is the `Data` folder. By default, both distances are calculated. To calculate only one of them, add its name (`Hamming` or `EqualWeights`):

```
LC_ALL=de_DE.UTF-8 dotnet run -c Release --project HumanActivityRecognition.Net -- HumanActivityRecognition.Net/Data EqualWeights
```

The program

1. decodes the recorded traces,
2. simulates missing traces (100 traces with 20,000 time steps of 60 s),
3. decodes the simulated traces,
4. calculates the confusion matrices, precision, recall and F1-score,
5. calculates the type-3 reconstruction quality.

Existing traces and decoded paths are reused, so a run with the included data only takes a few minutes. The program can be stopped and started again at any time.

There are two modes, selected by the first line of [Program.cs](HumanActivityRecognition.Net/Program.cs):

- `#define FinalResults` (default): only the setups with the best and worst sensors
- line commented out: the 56 sensor setups that are used for the rankings

### Repeat everything from the beginning

Delete `Decoded`, `Results/Real` and `Results/Simulated` in `Data/Experiments`. Also delete `Simulated` to simulate new traces. Because new traces are random, the simulated results will differ slightly. Run the 56 setups first, and then the final setups. Decoding takes several hours.

The lists of the best and worst sensors in `Program.cs` are not updated automatically. If the ranking changes, they have to be adapted before running the final setups.

### Create the model from the dataset

```
dotnet run -c Release --project CasasArubaParser -- HumanActivityRecognition.Net/Data/Model/data.gz
```

This writes `immediate.csv`, `output_place_60s.csv` and `timed.csv` to the current folder. `timed.csv` corresponds to `timed_1.csv` in `Data/Model`, but the rows are in random order.

### Run the tests

```
dotnet test ASPN.Net.Test
```

### Add a distance measure

Derive a class from `Distance` in `HumanActivityRecognition.Net/Distances` and add it to `Distance.All`. The saved paths are used, so nothing has to be decoded again.

## Dataset

`data.gz`, the recorded traces and the picture of the apartment are based on the Aruba dataset of the CASAS project at Washington State University, published under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/): https://doi.org/10.5281/zenodo.15708568

> D. J. Cook, A. S. Crandall, B. L. Thomas and N. C. Krishnan, "CASAS: A Smart Home in a Box", *IEEE Computer*, vol. 46, no. 7, pp. 62–69, 2013. https://doi.org/10.1109/MC.2012.328

## License

The source code is licensed under the [MIT License](LICENSE).

The MIT License does not cover the material from the CASAS dataset, which is licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) by its authors (see [Dataset](#dataset)):

- `Data/Model/data.gz`
- the recorded traces in `Data/Experiments/Real`, which were converted to another format and divided into sets
- the picture of the apartment `Data/Model/aruba.jpg` and the sensor images in `Data/Experiments/Results`, in which sensors were highlighted

The model files, the simulated traces, the decoded paths and the results were derived from this dataset. They are also provided under CC BY 4.0. Please cite the CASAS paper above when using any of these data.

## References

- P. Krenckel and C. Krull, "Ein Gütemaß für Virtuelle Stochastische Sensoren - Beobachtbarkeit Typ 3", *ARGESIM Report 21*, pp. 117–124, 2023. https://doi.org/10.11128/arep.21.a2116 (type-3 reconstruction quality)
- C. Krull, P. Krenckel and L. Fialho Müller, "Testing the applicability of virtual stochastic sensors in human activity recognition", *Human Activity and Behavior Analysis*, CRC Press, pp. 3–22, 2024.
