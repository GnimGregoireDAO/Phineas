import { currentLocale } from '../../../i18n'
import { Link } from 'react-router-dom'
import StatusBadge from '../../dashboard/components/StatusBadge'
import { messages } from '../messages'
import type { Vehicle } from '../types'

function formatMileage(mileage: number) {
  return `${mileage.toLocaleString(currentLocale())} ${messages.mileageUnit}`
}

// A single table is rendered at all widths; the stylesheet turns the rows into
// stacked cards below 640 px so mobile users do not need a second markup.
function VehicleTable({ vehicles }: { vehicles: Vehicle[] }) {
  return (
    <div className="vehicle-table-wrap">
      <table className="vehicle-table">
        <thead>
          <tr>
            <th scope="col">{messages.columnVehicle}</th>
            <th scope="col">{messages.columnStatus}</th>
            <th scope="col">{messages.columnVin}</th>
            <th scope="col">{messages.columnYear}</th>
            <th scope="col">{messages.columnMileage}</th>
            <th scope="col">
              <span className="visually-hidden">{messages.open}</span>
            </th>
          </tr>
        </thead>
        <tbody>
          {vehicles.map((vehicle) => (
            <tr key={vehicle.id}>
              <td data-label={messages.columnVehicle}>
                <strong>
                  {vehicle.year} {vehicle.make} {vehicle.model}
                </strong>
              </td>
              <td data-label={messages.columnStatus}>
                <StatusBadge status={vehicle.status} />
              </td>
              <td data-label={messages.columnVin}>{vehicle.vin ?? '—'}</td>
              <td data-label={messages.columnYear}>{vehicle.year}</td>
              <td data-label={messages.columnMileage}>{formatMileage(vehicle.mileage)}</td>
              <td data-label={messages.open}>
                <Link className="vehicle-open" to={`/vehicles/${vehicle.id}`}>
                  {messages.open}
                </Link>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

export default VehicleTable
